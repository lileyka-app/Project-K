using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.Common.Models.IdentityModule;

/// <summary>
/// What the person's offices in one kurin let them see to: which гуртки's вмілості, boxes and
/// точкування are theirs to act on. Worked out from the roles the way the token would be, so a
/// duty appears for exactly the people the page it leads to would let in. The permissions are that
/// kurin's own, its policy included (<c>IPermissionResolver</c>).
/// </summary>
public sealed class DutyRightsModel
{
    private readonly IReadOnlyCollection<PermissionModel> _permissions;
    private readonly IReadOnlySet<Guid> _ledGroupKeys;

    public DutyRightsModel(IReadOnlyCollection<PermissionModel> permissions, IReadOnlySet<Guid> ledGroupKeys)
    {
        _permissions = permissions;
        _ledGroupKeys = ledGroupKeys;
    }

    /// <summary>Whether (resource, action) is theirs over the whole kurin.</summary>
    public bool WholeKurin(ResourceType resource, ResourceAction action) =>
        RolePermissionRules.WidestScope(_permissions, resource, action) == Scope.KurinWide;

    /// <summary>Whether (resource, action) is theirs for this гурток: kurin-wide, or a гурток they lead.</summary>
    public bool ForGroup(ResourceType resource, ResourceAction action, Guid? groupKey) =>
        RolePermissionRules.WidestScope(_permissions, resource, action) switch
        {
            Scope.KurinWide => true,
            Scope.OwnGroups => groupKey is { } key && _ledGroupKeys.Contains(key),
            _ => false
        };

    /// <summary>Whether (resource, action) is theirs for at least one гурток.</summary>
    public bool ForAnyGroup(ResourceType resource, ResourceAction action) =>
        WholeKurin(resource, action) || (_ledGroupKeys.Count > 0 && RolePermissionRules.WidestScope(_permissions, resource, action) == Scope.OwnGroups);
}

/// <summary>The person in one kurin where they hold an office, as every duty source sees them.</summary>
/// <param name="KurinKey">The kurin where they hold the office.</param>
/// <param name="Agenda">How the agenda of that kurin sees them, for sources that read events.</param>
/// <param name="Rights">What their offices there let them act on.</param>
public sealed record DutyViewerModel(Guid KurinKey, AgendaViewerContextModel Agenda, DutyRightsModel Rights);

/// <summary>One thing a duty source found waiting on the viewer in their kurin; the collector names the kurin and the key.</summary>
/// <param name="Kind">What it is about; the dashboard knows where each kind is done.</param>
/// <param name="Count">How many of them; one for an event.</param>
/// <param name="GroupKey">The гурток whose box it is; null for the kurin's own box or the whole kurin.</param>
/// <param name="GroupName">That гурток's name.</param>
/// <param name="AgendaItemKey">For an event: which one.</param>
/// <param name="OccurrenceStartUtc">For an event: which occurrence.</param>
/// <param name="Title">For an event: its title; for a person's waiting ступені: their name.</param>
/// <param name="MemberKey">For a person's waiting ступені: whose card they are on.</param>
public sealed record PendingDutyModel(
    MyDutyKind Kind,
    int Count,
    Guid? GroupKey = null,
    string? GroupName = null,
    Guid? AgendaItemKey = null,
    DateTime? OccurrenceStartUtc = null,
    string? Title = null,
    Guid? MemberKey = null);
