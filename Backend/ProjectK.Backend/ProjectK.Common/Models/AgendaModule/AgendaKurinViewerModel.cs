using ProjectK.Common.Dtos.KurinModule;

namespace ProjectK.Common.Models.AgendaModule;

/// <summary>
/// One kurin the person stands in: how the agenda there sees them, the roles their offices there
/// amount to, and the гуртки they lead there.
/// </summary>
public sealed record AgendaKurinViewerModel(
    MembershipDto Membership,
    AgendaViewerContextModel Viewer,
    IReadOnlyList<string> Roles,
    IReadOnlySet<Guid> LedGroupKeys);
