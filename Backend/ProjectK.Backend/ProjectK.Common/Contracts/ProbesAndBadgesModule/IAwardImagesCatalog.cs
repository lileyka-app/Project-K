using ProjectK.Common.Models.ProbesAndBadgesModule;

namespace ProjectK.Common.Contracts.ProbesAndBadgesModule;

/// <summary>Pictures of the УПЮ відзначення, by level.</summary>
public interface IAwardImagesCatalog
{
    Task<CatalogImageModel?> GetAwardImageAsync(int level, bool colored, CancellationToken cancellationToken = default);
}
