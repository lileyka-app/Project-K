using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Entities.KraiModule;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Features.Profile;

/// <summary>The край's profile as the admin edits it.</summary>
public sealed record GetKraiProfileQuery(string KraiCode) : IRequest<ServiceResult<KraiProfileEditorDto>>;

internal sealed class GetKraiProfileQueryHandler(
    IUnitOfWork unitOfWork)
    : IRequestHandler<GetKraiProfileQuery, ServiceResult<KraiProfileEditorDto>>
{
    public async Task<ServiceResult<KraiProfileEditorDto>> Handle(GetKraiProfileQuery request, CancellationToken cancellationToken)
    {
        var code = Krai.NormalizeCode(request.KraiCode) ?? string.Empty;
        var krai = await unitOfWork.Krais.GetAsync(code, cancellationToken);
        if (krai is null)
        {
            return KraiErrors.NotFound<KraiProfileEditorDto>();
        }

        var revision = await unitOfWork.Krais.GetLatestProfileRevisionAsync(code, cancellationToken);
        // A revision that does not parse is shown empty: saving over it is how it gets fixed.
        var document = KraiProfileRevisionService.TryParse(revision?.Json);
        return new ServiceResult<KraiProfileEditorDto>(ResultType.Success, krai.ToEditorDto(revision?.Revision ?? 0, document));
    }
}

/// <summary>Every saved revision of the край's profile, newest first.</summary>
public sealed record GetKraiProfileRevisionsQuery(string KraiCode) : IRequest<ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>>;

internal sealed class GetKraiProfileRevisionsQueryHandler(
    IUnitOfWork unitOfWork,
    IIdentityModule identity)
    : IRequestHandler<GetKraiProfileRevisionsQuery, ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>>
{
    public async Task<ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>> Handle(GetKraiProfileRevisionsQuery request, CancellationToken cancellationToken)
    {
        var code = Krai.NormalizeCode(request.KraiCode) ?? string.Empty;
        if (!await unitOfWork.Krais.ExistsAsync(code, cancellationToken))
        {
            return KraiErrors.NotFound<IReadOnlyList<KraiProfileRevisionDto>>();
        }

        var revisions = await unitOfWork.Krais.GetProfileRevisionsAsync(code, cancellationToken);
        var names = await identity.GetAccountNamesAsync(revisions.Select(r => r.CreatedByUserKey).OfType<Guid>().ToHashSet(), cancellationToken);

        IReadOnlyList<KraiProfileRevisionDto> response = revisions
            .Select(r => r.ToDto(r.CreatedByUserKey is { } key ? names.GetValueOrDefault(key) : null))
            .ToList();

        return new ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>(ResultType.Success, response);
    }
}

/// <summary>The card fields a kurin may hide, for its settings page.</summary>
public sealed record GetKurinCardFieldsQuery(Guid KurinKey) : IRequest<ServiceResult<IReadOnlyList<KurinCardFieldDto>>>;

internal sealed class GetKurinCardFieldsQueryHandler(
    IUnitOfWork unitOfWork,
    KraiProfileService profiles)
    : IRequestHandler<GetKurinCardFieldsQuery, ServiceResult<IReadOnlyList<KurinCardFieldDto>>>
{
    public async Task<ServiceResult<IReadOnlyList<KurinCardFieldDto>>> Handle(GetKurinCardFieldsQuery request, CancellationToken cancellationToken)
    {
        var kurin = await unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        var profile = kurin is null ? null : await profiles.GetForKraiAsync(kurin.KraiCode, cancellationToken);
        return kurin is null || profile is null
            ? ServiceResult<IReadOnlyList<KurinCardFieldDto>>.Failure(ResultType.NotFound, KraiErrors.KurinNotFound, "Kurin not found.")
            : new ServiceResult<IReadOnlyList<KurinCardFieldDto>>(ResultType.Success, profile.CardFields.ToCardFieldDtos(kurin.HiddenCardFields));
    }
}

/// <summary>The profile a kurin works under, for the web and the PWA to read once per kurin.</summary>
public sealed record GetKurinProfileQuery(Guid KurinKey) : IRequest<ServiceResult<KraiProfileDto>>;

internal sealed class GetKurinProfileQueryHandler(
    KraiProfileService profiles)
    : IRequestHandler<GetKurinProfileQuery, ServiceResult<KraiProfileDto>>
{
    public async Task<ServiceResult<KraiProfileDto>> Handle(GetKurinProfileQuery request, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetForKurinAsync(request.KurinKey, cancellationToken);
        return profile is null
            ? ServiceResult<KraiProfileDto>.Failure(ResultType.NotFound, KraiErrors.KurinNotFound, "Kurin not found.")
            : new ServiceResult<KraiProfileDto>(ResultType.Success, profile);
    }
}
