using MediatR;
using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KraiModule;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Features.Profile;

/// <summary>Which of them the kurin hides; a key it may not hide is dropped.</summary>
public sealed record SetKurinCardFieldsCommand(Guid KurinKey, IReadOnlyCollection<string> Hidden) : IRequest<ServiceResult<IReadOnlyList<KurinCardFieldDto>>>;

internal sealed class SetKurinCardFieldsCommandHandler : IRequestHandler<SetKurinCardFieldsCommand, ServiceResult<IReadOnlyList<KurinCardFieldDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly KraiProfileService _profiles;
    private readonly IBackendCacheService _cache;
    private readonly IJournalModule _audit;

    /// <summary>What the kurin's journal calls this setting.</summary>
    public const string Label = "Поля картки";

    public SetKurinCardFieldsCommandHandler(IUnitOfWork unitOfWork, KraiProfileService profiles, IBackendCacheService cache, IJournalModule audit)
    {
        _unitOfWork = unitOfWork;
        _profiles = profiles;
        _cache = cache;
        _audit = audit;
    }

    public async Task<ServiceResult<IReadOnlyList<KurinCardFieldDto>>> Handle(SetKurinCardFieldsCommand request, CancellationToken cancellationToken)
    {
        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        var profile = kurin is null ? null : await _profiles.GetForKraiAsync(kurin.KraiCode, cancellationToken);
        if (kurin is null || profile is null)
        {
            return ServiceResult<IReadOnlyList<KurinCardFieldDto>>.Failure(ResultType.NotFound, KraiErrors.KurinNotFound, "Kurin not found.");
        }

        var hideable = profile.CardFields.Hideable().Select(field => field.Key).ToHashSet(StringComparer.Ordinal);
        var hiddenBefore = kurin.HiddenCardFields;
        kurin.HiddenCardFields = KurinHiddenCardFieldRules.Write(request.Hidden.Where(hideable.Contains));
        _unitOfWork.Kurins.Update(kurin, cancellationToken);

        // One change for the whole list: a card field's key can be the very name the journal
        // keeps private (address, school), and a field per key would be recorded without its values.
        var changes = JournalChangeRules.Of((
            "hiddenFields",
            HiddenLabels(profile.CardFields, hiddenBefore),
            HiddenLabels(profile.CardFields, kurin.HiddenCardFields)));
        if (changes.Count > 0)
        {
            await _audit.RecordAsync(
                new KurinJournalEntryModel(JournalArea.Settings, JournalActionRules.Settings.CardFieldsChanged, kurin.KurinKey, Label, Changes: changes, KurinKey: kurin.KurinKey),
                cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _cache.Invalidate(BackendCacheRules.KurinReads);

        return new ServiceResult<IReadOnlyList<KurinCardFieldDto>>(ResultType.Success, profile.CardFields.ToCardFieldDtos(kurin.HiddenCardFields));
    }

    /// <summary>The hidden fields by the names the settings page shows, in its order; a key no longer offered is named by itself.</summary>
    private static string HiddenLabels(KraiCardFieldsSettingsDto card, string? hiddenJson)
    {
        var hidden = KurinHiddenCardFieldRules.Read(hiddenJson);
        var offered = card.Hideable();
        var labels = offered.Where(field => hidden.Contains(field.Key)).Select(field => field.Label)
            .Concat(hidden.Where(key => offered.All(field => field.Key != key)).Order(StringComparer.Ordinal));
        return string.Join(", ", labels);
    }
}
