using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Models;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;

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
