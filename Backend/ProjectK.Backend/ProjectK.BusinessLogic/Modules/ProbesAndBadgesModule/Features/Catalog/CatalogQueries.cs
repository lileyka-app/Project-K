using MediatR;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using ProjectK.Common.Models.Shared;
using CatalogBadge = ProjectK.Common.Dtos.ProbesAndBadgesModule.BadgeDto;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Catalog;

/// <summary>The illustration for an award level, coloured or plain, as the catalogue publishes it.</summary>
public sealed record GetAwardImageQuery(int Level, bool Colored) : IRequest<ServiceResult<CatalogImageModel>>;

internal sealed class GetAwardImageQueryHandler : IRequestHandler<GetAwardImageQuery, ServiceResult<CatalogImageModel>>
{
    private readonly IAwardImagesCatalogService _images;

    public GetAwardImageQueryHandler(IAwardImagesCatalogService images)
    {
        _images = images;
    }

    public async Task<ServiceResult<CatalogImageModel>> Handle(GetAwardImageQuery request, CancellationToken cancellationToken)
    {
        var image = await _images.GetAwardImageAsync(request.Level, request.Colored, cancellationToken);
        return image is null
            ? ServiceResult<CatalogImageModel>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.AwardImageNotFound, "No award image exists for this level.")
            : new ServiceResult<CatalogImageModel>(ResultType.Success, image);
    }
}

/// <summary>One badge definition by its catalogue id.</summary>
public sealed record GetBadgeQuery(string Id) : IRequest<ServiceResult<CatalogBadge>>;

internal sealed class GetBadgeQueryHandler : IRequestHandler<GetBadgeQuery, ServiceResult<CatalogBadge>>
{
    private readonly IBadgeCatalogService _catalog;

    public GetBadgeQueryHandler(IBadgeCatalogService catalog)
    {
        _catalog = catalog;
    }

    public Task<ServiceResult<CatalogBadge>> Handle(GetBadgeQuery request, CancellationToken cancellationToken)
    {
        var badge = _catalog.GetBadgeById(request.Id);
        return Task.FromResult(badge is null
            ? ServiceResult<CatalogBadge>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.BadgeNotFound, "No badge with this id is in the catalogue.")
            : new ServiceResult<CatalogBadge>(ResultType.Success, badge));
    }
}

/// <summary>The badge catalogue's categories and levels, for building filters.</summary>
public sealed record GetBadgesMetadataQuery : IRequest<ServiceResult<BadgesMetadataDto>>;

internal sealed class GetBadgesMetadataQueryHandler : IRequestHandler<GetBadgesMetadataQuery, ServiceResult<BadgesMetadataDto>>
{
    private readonly IBadgeCatalogService _catalog;

    public GetBadgesMetadataQueryHandler(IBadgeCatalogService catalog)
    {
        _catalog = catalog;
    }

    public Task<ServiceResult<BadgesMetadataDto>> Handle(GetBadgesMetadataQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ServiceResult<BadgesMetadataDto>(ResultType.Success, _catalog.GetBadgesMetadata()));
    }
}

/// <summary>Badge definitions, the first <paramref name="Take"/> of them.</summary>
public sealed record GetBadgesQuery(int Take) : IRequest<ServiceResult<IReadOnlyList<CatalogBadge>>>
{
    public const int DefaultPage = 200;
    public const int MaxPage = 500;
}

internal sealed class GetBadgesQueryHandler : IRequestHandler<GetBadgesQuery, ServiceResult<IReadOnlyList<CatalogBadge>>>
{
    private readonly IBadgeCatalogService _catalog;

    public GetBadgesQueryHandler(IBadgeCatalogService catalog)
    {
        _catalog = catalog;
    }

    public Task<ServiceResult<IReadOnlyList<CatalogBadge>>> Handle(GetBadgesQuery request, CancellationToken cancellationToken)
    {
        // The catalog is a few hundred entries; a page past that is the whole thing, and a
        // non-positive request is a mistake answered with the default rather than nothing.
        var page = request.Take <= 0 ? GetBadgesQuery.DefaultPage : Math.Min(request.Take, GetBadgesQuery.MaxPage);
        return Task.FromResult(new ServiceResult<IReadOnlyList<CatalogBadge>>(ResultType.Success, _catalog.GetBadges(page)));
    }
}

/// <summary>The ступені and senior відзначення with their pictures, as the catalogue publishes them.</summary>
public sealed record GetCatalogAwardsQuery : IRequest<ServiceResult<IReadOnlyList<CatalogAwardDto>>>;

internal sealed class GetCatalogAwardsQueryHandler : IRequestHandler<GetCatalogAwardsQuery, ServiceResult<IReadOnlyList<CatalogAwardDto>>>
{
    private readonly IAwardsCatalogService _catalog;

    public GetCatalogAwardsQueryHandler(IAwardsCatalogService catalog)
    {
        _catalog = catalog;
    }

    public Task<ServiceResult<IReadOnlyList<CatalogAwardDto>>> Handle(GetCatalogAwardsQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ServiceResult<IReadOnlyList<CatalogAwardDto>>(ResultType.Success, _catalog.GetAll()));
    }
}

/// <summary>One probe with its points grouped as they are presented in the book.</summary>
public sealed record GetGroupedProbeQuery(string ProbeId) : IRequest<ServiceResult<GroupedProbeDto>>;

internal sealed class GetGroupedProbeQueryHandler : IRequestHandler<GetGroupedProbeQuery, ServiceResult<GroupedProbeDto>>
{
    private readonly IProbeCatalogService _catalog;

    public GetGroupedProbeQueryHandler(IProbeCatalogService catalog)
    {
        _catalog = catalog;
    }

    public Task<ServiceResult<GroupedProbeDto>> Handle(GetGroupedProbeQuery request, CancellationToken cancellationToken)
    {
        var probe = _catalog.GetGroupedProbeById(request.ProbeId);
        return Task.FromResult(probe is null
            ? ServiceResult<GroupedProbeDto>.Failure(ResultType.NotFound, ProbesAndBadgesErrors.ProbeNotFound, "No probe with this id is in the catalogue.")
            : new ServiceResult<GroupedProbeDto>(ResultType.Success, probe));
    }
}

/// <summary>The вмілості a kurin's members may start, by its край's profile.</summary>
public sealed record GetKurinBadgesQuery(Guid KurinKey) : IRequest<ServiceResult<IReadOnlyList<CatalogBadge>>>;

internal sealed class GetKurinBadgesQueryHandler : IRequestHandler<GetKurinBadgesQuery, ServiceResult<IReadOnlyList<CatalogBadge>>>
{
    private readonly IKurinCatalogService _catalog;

    public GetKurinBadgesQueryHandler(IKurinCatalogService catalog)
    {
        _catalog = catalog;
    }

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

internal sealed class GetProbesQueryHandler : IRequestHandler<GetProbesQuery, ServiceResult<IReadOnlyList<ProbeSummaryDto>>>
{
    private readonly IProbeCatalogService _catalog;

    public GetProbesQueryHandler(IProbeCatalogService catalog)
    {
        _catalog = catalog;
    }

    public Task<ServiceResult<IReadOnlyList<ProbeSummaryDto>>> Handle(GetProbesQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ServiceResult<IReadOnlyList<ProbeSummaryDto>>(ResultType.Success, _catalog.GetProbeSummaries()));
    }
}
