using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.Common.Contracts.ProbesAndBadgesModule;

/// <summary>The probes from the catalogue service, as last fetched.</summary>
public interface IProbesCatalogService
{
    /// <summary>The same counter as <see cref="IBadgesCatalogService.Version"/>.</summary>
    long Version { get; }

    IReadOnlyList<ProbeModel> GetAll();

    ProbeModel? GetById(string id);
}
