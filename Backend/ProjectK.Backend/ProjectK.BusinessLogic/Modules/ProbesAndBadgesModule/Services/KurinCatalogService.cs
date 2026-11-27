using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Models;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>
/// The вмілості a kurin is offered: the catalogue's entries from the source краї of its край's
/// profile, less the ones the profile hides. Only what is offered for a new start; whatever a member
/// already has is still read from the whole catalogue, so nothing started disappears. Проби are not
/// filtered here: which edition of them a person walks is <see cref="ProbeSequenceRules"/>'s to say.
/// </summary>
internal interface IKurinCatalogService
{
    /// <summary>Null when the kurin does not exist.</summary>
    Task<KurinCatalogViewModel?> ForAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

internal sealed class KurinCatalogService : IKurinCatalogService
{
    private readonly IKraiModule _profiles;
    private readonly IBadgesCatalogService _badges;

    public KurinCatalogService(IKraiModule profiles, IBadgesCatalogService badges)
    {
        _profiles = profiles;
        _badges = badges;
    }

    public async Task<KurinCatalogViewModel?> ForAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var profile = await _profiles.GetForKurinAsync(kurinKey, cancellationToken);
        if (profile is null)
        {
            return null;
        }

        var catalog = profile.Catalog;
        var badgeSources = catalog.BadgeSources.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var hiddenBadges = catalog.HiddenBadges.ToHashSet(StringComparer.Ordinal);

        // A вмілість the catalogue gives no край belongs to no source, so no kurin is offered it.
        return new KurinCatalogViewModel(
            _badges.GetAll().Where(b => badgeSources.Contains(b.KraiCode) && !hiddenBadges.Contains(b.Id)).ToList());
    }
}
