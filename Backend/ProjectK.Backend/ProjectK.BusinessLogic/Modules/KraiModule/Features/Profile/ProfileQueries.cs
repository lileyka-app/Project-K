using MediatR;
using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Features.Profile;

/// <summary>The край's profile as the admin edits it.</summary>
public sealed record GetKraiProfileQuery(string KraiCode) : IRequest<ServiceResult<KraiProfileEditorDto>>;

internal sealed class GetKraiProfileQueryHandler : IRequestHandler<GetKraiProfileQuery, ServiceResult<KraiProfileEditorDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetKraiProfileQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<KraiProfileEditorDto>> Handle(GetKraiProfileQuery request, CancellationToken cancellationToken)
    {
        var code = Krai.NormalizeCode(request.KraiCode) ?? string.Empty;
        var krai = await _unitOfWork.Krais.GetAsync(code, cancellationToken);
        if (krai is null)
        {
            return KraiErrors.NotFound<KraiProfileEditorDto>();
        }

        var revision = await _unitOfWork.Krais.GetLatestProfileRevisionAsync(code, cancellationToken);
        // A revision that does not parse is shown empty: saving over it is how it gets fixed.
        var document = KraiProfileRevisionService.TryParse(revision?.Json);
        return new ServiceResult<KraiProfileEditorDto>(ResultType.Success, krai.ToEditorDto(revision?.Revision ?? 0, document));
    }
}

/// <summary>Every saved revision of the край's profile, newest first.</summary>
public sealed record GetKraiProfileRevisionsQuery(string KraiCode) : IRequest<ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>>;

internal sealed class GetKraiProfileRevisionsQueryHandler : IRequestHandler<GetKraiProfileRevisionsQuery, ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityModule _identity;

    public GetKraiProfileRevisionsQueryHandler(IUnitOfWork unitOfWork, IIdentityModule identity)
    {
        _unitOfWork = unitOfWork;
        _identity = identity;
    }

    public async Task<ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>> Handle(GetKraiProfileRevisionsQuery request, CancellationToken cancellationToken)
    {
        var code = Krai.NormalizeCode(request.KraiCode) ?? string.Empty;
        if (!await _unitOfWork.Krais.ExistsAsync(code, cancellationToken))
        {
            return KraiErrors.NotFound<IReadOnlyList<KraiProfileRevisionDto>>();
        }

        var revisions = await _unitOfWork.Krais.GetProfileRevisionsAsync(code, cancellationToken);
        var names = await _identity.GetAccountNamesAsync(revisions.Select(r => r.CreatedByUserKey).OfType<Guid>().ToHashSet(), cancellationToken);

        IReadOnlyList<KraiProfileRevisionDto> response = revisions
            .Select(r => r.ToDto(r.CreatedByUserKey is { } key ? names.GetValueOrDefault(key) : null))
            .ToList();

        return new ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>(ResultType.Success, response);
    }
}

/// <summary>The card fields a kurin may hide, for its settings page.</summary>
public sealed record GetKurinCardFieldsQuery(Guid KurinKey) : IRequest<ServiceResult<IReadOnlyList<KurinCardFieldDto>>>;

internal sealed class GetKurinCardFieldsQueryHandler : IRequestHandler<GetKurinCardFieldsQuery, ServiceResult<IReadOnlyList<KurinCardFieldDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly KraiProfileService _profiles;

    public GetKurinCardFieldsQueryHandler(IUnitOfWork unitOfWork, KraiProfileService profiles)
    {
        _unitOfWork = unitOfWork;
        _profiles = profiles;
    }

    public async Task<ServiceResult<IReadOnlyList<KurinCardFieldDto>>> Handle(GetKurinCardFieldsQuery request, CancellationToken cancellationToken)
    {
        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        var profile = kurin is null ? null : await _profiles.GetForKraiAsync(kurin.KraiCode, cancellationToken);
        return kurin is null || profile is null
            ? ServiceResult<IReadOnlyList<KurinCardFieldDto>>.Failure(ResultType.NotFound, KraiErrors.KurinNotFound, "Kurin not found.")
            : new ServiceResult<IReadOnlyList<KurinCardFieldDto>>(ResultType.Success, profile.CardFields.ToCardFieldDtos(kurin.HiddenCardFields));
    }
}

/// <summary>The profile a kurin works under, for the web and the PWA to read once per kurin.</summary>
public sealed record GetKurinProfileQuery(Guid KurinKey) : IRequest<ServiceResult<KraiProfileDto>>;

internal sealed class GetKurinProfileQueryHandler : IRequestHandler<GetKurinProfileQuery, ServiceResult<KraiProfileDto>>
{
    private readonly KraiProfileService _profiles;

    public GetKurinProfileQueryHandler(KraiProfileService profiles)
    {
        _profiles = profiles;
    }

    public async Task<ServiceResult<KraiProfileDto>> Handle(GetKurinProfileQuery request, CancellationToken cancellationToken)
    {
        var profile = await _profiles.GetForKurinAsync(request.KurinKey, cancellationToken);
        return profile is null
            ? ServiceResult<KraiProfileDto>.Failure(ResultType.NotFound, KraiErrors.KurinNotFound, "Kurin not found.")
            : new ServiceResult<KraiProfileDto>(ResultType.Success, profile);
    }
}
