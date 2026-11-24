using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.Common.Contracts.KurinModule;

/// <summary>
/// The kurin's door: every question another module may ask of the kurin, gathered over its narrow
/// faces — memberships, offices, tags and their visibility, the kurin itself, probe editions and a
/// new kurin's founder. A consumer may hold the one face it needs; each face is answered by the same
/// module, and nothing else reads the kurin's tables.
/// </summary>
public interface IKurinModule
    : IKurinDirectory, IKurinTagDirectory, IKurinTagVisibility, IMembershipDirectory, IOfficeDirectory, IGroupProbeEditions, IKurinFounderWriter
{
    /// <summary>ступені in the viewer's kurin waiting for them to confirm; empty when nothing is theirs to do.</summary>
    Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default);
}
