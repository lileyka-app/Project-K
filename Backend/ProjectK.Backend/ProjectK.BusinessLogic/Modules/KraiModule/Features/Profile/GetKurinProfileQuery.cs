using MediatR;
using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Features.Profile;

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
