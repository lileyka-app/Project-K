using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using CatalogBadge = ProjectK.Common.Dtos.ProbesAndBadgesModule.BadgeDto;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Catalog;

/// <summary>The illustration for an award level, coloured or plain, as the catalogue publishes it.</summary>
public sealed record GetAwardImageQuery(int Level, bool Colored) : IRequest<ServiceResult<CatalogImageModel>>;

internal sealed class GetAwardImageQueryHandler(
    IAwardImagesCatalogService images)
    : IRequestHandler<GetAwardImageQuery, ServiceResult<CatalogImageModel>>
{
    public async Task<ServiceResult<CatalogImageModel>> Handle(GetAwardImageQuery request, CancellationToken cancellationToken)
    {
        var image = await images.GetAwardImageAsync(request.Level, request.Colored, cancellationToken);
        return image is null
            ? ServiceResult<CatalogImageModel>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.AwardImageNotFound, "No award image exists for this level.")
            : new ServiceResult<CatalogImageModel>(ResultType.Success, image);
    }
}

/// <summary>One badge definition by its catalogue id.</summary>
public sealed record GetBadgeQuery(string Id) : IRequest<ServiceResult<CatalogBadge>>;

internal sealed class GetBadgeQueryHandler(
    IBadgeCatalogService catalog)
    : IRequestHandler<GetBadgeQuery, ServiceResult<CatalogBadge>>
{
    public Task<ServiceResult<CatalogBadge>> Handle(GetBadgeQuery request, CancellationToken cancellationToken)
    {
        var badge = catalog.GetBadgeById(request.Id);
        return Task.FromResult(badge is null
            ? ServiceResult<CatalogBadge>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.BadgeNotFound, "No badge with this id is in the catalogue.")
            : new ServiceResult<CatalogBadge>(ResultType.Success, badge));
    }
}

/// <summary>The badge catalogue's categories and levels, for building filters.</summary>
public sealed record GetBadgesMetadataQuery : IRequest<ServiceResult<BadgesMetadataDto>>;

internal sealed class GetBadgesMetadataQueryHandler(
    IBadgeCatalogService catalog)
    : IRequestHandler<GetBadgesMetadataQuery, ServiceResult<BadgesMetadataDto>>
{
    public Task<ServiceResult<BadgesMetadataDto>> Handle(GetBadgesMetadataQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ServiceResult<BadgesMetadataDto>(ResultType.Success, catalog.GetBadgesMetadata()));
    }
}

/// <summary>Badge definitions, the first <paramref name="Take"/> of them.</summary>
public sealed record GetBadgesQuery(int Take) : IRequest<ServiceResult<IReadOnlyList<CatalogBadge>>>
{
    public const int DefaultPage = 200;
    public const int MaxPage = 500;
}

internal sealed class GetBadgesQueryHandler(
    IBadgeCatalogService catalog)
    : IRequestHandler<GetBadgesQuery, ServiceResult<IReadOnlyList<CatalogBadge>>>
{
    public Task<ServiceResult<IReadOnlyList<CatalogBadge>>> Handle(GetBadgesQuery request, CancellationToken cancellationToken)
    {
        // The catalog is a few hundred entries; a page past that is the whole thing, and a
        // non-positive request is a mistake answered with the default rather than nothing.
        var page = request.Take <= 0 ? GetBadgesQuery.DefaultPage : Math.Min(request.Take, GetBadgesQuery.MaxPage);
        return Task.FromResult(new ServiceResult<IReadOnlyList<CatalogBadge>>(ResultType.Success, catalog.GetBadges(page)));
    }
}

/// <summary>The ступені and senior відзначення with their pictures, as the catalogue publishes them.</summary>
public sealed record GetCatalogAwardsQuery : IRequest<ServiceResult<IReadOnlyList<CatalogAwardDto>>>;

internal sealed class GetCatalogAwardsQueryHandler(
    IAwardsCatalogService catalog)
    : IRequestHandler<GetCatalogAwardsQuery, ServiceResult<IReadOnlyList<CatalogAwardDto>>>
{
    public Task<ServiceResult<IReadOnlyList<CatalogAwardDto>>> Handle(GetCatalogAwardsQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ServiceResult<IReadOnlyList<CatalogAwardDto>>(ResultType.Success, catalog.GetAll()));
    }
}

/// <summary>One probe with its points grouped as they are presented in the book.</summary>
public sealed record GetGroupedProbeQuery(string ProbeId) : IRequest<ServiceResult<GroupedProbeDto>>;

internal sealed class GetGroupedProbeQueryHandler(
    IProbeCatalogService catalog)
    : IRequestHandler<GetGroupedProbeQuery, ServiceResult<GroupedProbeDto>>
{
    public Task<ServiceResult<GroupedProbeDto>> Handle(GetGroupedProbeQuery request, CancellationToken cancellationToken)
    {
        var probe = catalog.GetGroupedProbeById(request.ProbeId);
        return Task.FromResult(probe is null
            ? ServiceResult<GroupedProbeDto>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.ProbeNotFound, "No probe with this id is in the catalogue.")
            : new ServiceResult<GroupedProbeDto>(ResultType.Success, probe));
    }
}

/// <summary>The вмілості a kurin's members may start, by its край's profile.</summary>
public sealed record GetKurinBadgesQuery(Guid KurinKey) : IRequest<ServiceResult<IReadOnlyList<CatalogBadge>>>;

internal sealed class GetKurinBadgesQueryHandler(
    IKurinCatalogService catalog)
    : IRequestHandler<GetKurinBadgesQuery, ServiceResult<IReadOnlyList<CatalogBadge>>>
{
    private readonly IKurinCatalogService _catalog = catalog;

    public async Task<ServiceResult<IReadOnlyList<CatalogBadge>>> Handle(GetKurinBadgesQuery request, CancellationToken cancellationToken)
    {
        var catalog = await _catalog.ForAsync(request.KurinKey, cancellationToken);
        return catalog is null
            ? ServiceResult<IReadOnlyList<CatalogBadge>>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.KurinNotFound, "Kurin not found.")
            : new ServiceResult<IReadOnlyList<CatalogBadge>>(ResultType.Success, catalog.Badges);
    }
}

/// <summary>Every probe definition in the catalogue.</summary>
public sealed record GetProbesQuery : IRequest<ServiceResult<IReadOnlyList<ProbeSummaryDto>>>;

internal sealed class GetProbesQueryHandler(
    IProbeCatalogService catalog)
    : IRequestHandler<GetProbesQuery, ServiceResult<IReadOnlyList<ProbeSummaryDto>>>
{
    public Task<ServiceResult<IReadOnlyList<ProbeSummaryDto>>> Handle(GetProbesQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ServiceResult<IReadOnlyList<ProbeSummaryDto>>(ResultType.Success, catalog.GetProbeSummaries()));
    }
}
