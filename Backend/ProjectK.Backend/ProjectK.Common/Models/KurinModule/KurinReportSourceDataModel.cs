using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.KurinModule;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>
/// Everything the report is assembled from, read in one pass. The people, their memberships and the
/// впорядники come as values, not as the member module's entities. What people have earned is not
/// here: that belongs to the probes and вмілості module and is asked of it through
/// <c>IMemberProgressDirectory</c>.
/// </summary>
public sealed record KurinReportSourceDataModel(
    Kurin Kurin,
    IReadOnlyList<Group> Groups,
    IReadOnlyList<KurinReportSourceMentorModel> MentorAssignments,
    IReadOnlyList<KurinReportSourceMemberModel> Members,
    IReadOnlyDictionary<Guid, AppUser> UsersByKey,
    IReadOnlyDictionary<Guid, KurinMembershipModel> MembershipByMemberKey);
