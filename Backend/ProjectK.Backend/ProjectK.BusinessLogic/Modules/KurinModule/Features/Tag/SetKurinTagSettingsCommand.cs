using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.KurinModule.Tags;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Tag;

/// <summary>
/// Turns tags on or off and says whether people see their own. Turning them off hides them
/// everywhere but keeps them: on again, everything is where it was. A choice equal to the branch's
/// default is stored as no choice, so the kurin keeps following the default.
/// </summary>
public sealed record SetKurinTagSettingsCommand(Guid KurinKey, bool Enabled, bool OwnTagsVisible)
    : IRequest<ServiceResult<KurinTagSettingsDto>>;

internal sealed class SetKurinTagSettingsCommandHandler : IRequestHandler<SetKurinTagSettingsCommand, ServiceResult<KurinTagSettingsDto>>
{
    /// <summary>What the kurin's journal calls this setting.</summary>
    public const string Label = "Теги";

    private readonly IUnitOfWork _uow;
    private readonly IKurinTagVisibilityService _visibility;
    private readonly IJournalModule _audit;

    public SetKurinTagSettingsCommandHandler(IUnitOfWork uow, IKurinTagVisibilityService visibility, IJournalModule audit)
    {
        _uow = uow;
        _visibility = visibility;
        _audit = audit;
    }

    public async Task<ServiceResult<KurinTagSettingsDto>> Handle(SetKurinTagSettingsCommand request, CancellationToken cancellationToken)
    {
        var before = await _visibility.SettingsAsync(request.KurinKey, cancellationToken);
        if (before is null)
        {
            return KurinErrors.NotFound<KurinTagSettingsDto>();
        }

        var stored = await _uow.KurinTags.GetSettingsAsync(request.KurinKey, cancellationToken);
        if (stored is null)
        {
            stored = new KurinTagSettings { KurinKey = request.KurinKey };
            _uow.KurinTags.AddSettings(stored);
        }

        stored.Enabled = request.Enabled == before.EnabledByDefault ? null : request.Enabled;
        stored.OwnTagsVisible = request.OwnTagsVisible;

        var changes = JournalChangeRules.Of(
            ("enabled", before.Enabled, request.Enabled),
            ("ownTagsVisible", before.OwnTagsVisible, request.OwnTagsVisible));
        if (changes.Count > 0)
        {
            await _audit.RecordAsync(
                new KurinJournalEntryModel(JournalArea.Settings, JournalActionRules.Settings.TagSettingsChanged, request.KurinKey, Label,
                    Changes: changes, KurinKey: request.KurinKey),
                cancellationToken);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        return new ServiceResult<KurinTagSettingsDto>(ResultType.Success,
            new KurinTagSettingsDto(request.Enabled, before.EnabledByDefault, request.OwnTagsVisible));
    }
}
