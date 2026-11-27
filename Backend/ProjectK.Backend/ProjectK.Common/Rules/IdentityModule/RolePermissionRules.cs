using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.Common.Rules.IdentityModule;

/// <summary>
/// Resolves role names into permissions: the static grants of <see cref="RoleGrantRules"/>, and on top of
/// them the pairs each kurin sets in its <see cref="KurinCapabilitiesModel"/>.
/// </summary>
public static class RolePermissionRules
{
    /// <summary>
    /// Expands a set of role names into the union of their permissions under the default kurin
    /// policy. Where the kurin is known, resolve against its own policy instead.
    /// </summary>
    public static IReadOnlyCollection<PermissionModel> Resolve(IEnumerable<string> roles) =>
        Resolve(roles, KurinCapabilitiesModel.Default);

    /// <summary>
    /// Expands a set of role names into the union of their permissions in a kurin with
    /// <paramref name="policy"/>: the static grants, plus what the policy gives their audiences.
    /// </summary>
    public static IReadOnlyCollection<PermissionModel> Resolve(IEnumerable<string> roles, KurinCapabilitiesModel policy)
    {
        var held = roles as IReadOnlyCollection<string> ?? roles.ToList();
        var permissions = CollectStaticGrants(held);
        permissions.UnionWith(policy.Grants(PolicyAudienceRules.For(held)));
        return permissions;
    }

    /// <summary>
    /// The grants that do not depend on any kurin's policy. Holds no configurable pair except the
    /// self-service <c>Own</c> ones — and, for the admin, everything.
    /// </summary>
    public static IReadOnlySet<PermissionModel> StaticGrants(IEnumerable<string> roles) => CollectStaticGrants(roles);

    private static HashSet<PermissionModel> CollectStaticGrants(IEnumerable<string> roles)
    {
        var permissions = new HashSet<PermissionModel>();
        foreach (var role in roles)
        {
            permissions.UnionWith(RoleGrantRules.For(role));
        }

        return permissions;
    }

    /// <summary>
    /// The offices <paramref name="roles"/> may put people into or take them out of. Only the head of
    /// each провід assigns, and never his own office — so a Писар cannot touch the Скарбник.
    /// </summary>
    public static IReadOnlySet<(LeadershipType Type, OfficeRole Role)> AssignableOffices(IEnumerable<string> roles)
    {
        var assignable = new HashSet<(LeadershipType, OfficeRole)>();
        foreach (var role in roles)
        {
            if (role.Equals(SystemRoleRules.Admin, StringComparison.OrdinalIgnoreCase)
                || role == SystemRoleRules.ForOffice(LeadershipType.KV, OfficeRole.Zvyazkovyi))
            {
                foreach (var office in LeadershipOfficeRules.All())
                {
                    assignable.Add(office);
                }

                continue;
            }

            // The впорядник is who appoints a гурток's провід, its Гуртковий included. Which гуртки
            // is the resource check's business: Leadership:Update reaches only those he leads.
            if (role == SystemRoleRules.ForOffice(LeadershipType.KV, OfficeRole.Vykhovnyk))
            {
                foreach (var office in LeadershipOfficeRules.Grouping[LeadershipType.Group])
                {
                    assignable.Add((LeadershipType.Group, office));
                }

                continue;
            }

            if (role == SystemRoleRules.ForOffice(LeadershipType.Kurin, OfficeRole.Kurinnuy))
            {
                AddBodyExceptHead(assignable, LeadershipType.Kurin, OfficeRole.Kurinnuy);
            }
            else if (role == SystemRoleRules.ForOffice(LeadershipType.Group, OfficeRole.Hurtkoviy))
            {
                AddBodyExceptHead(assignable, LeadershipType.Group, OfficeRole.Hurtkoviy);
            }
        }

        return assignable;
    }

    /// <summary>Whether the roles grant whole-kurin management (Зв'язковий/admin).</summary>
    public static bool GrantsWholeKurinManagement(IEnumerable<string> roles) =>
        WidestScope(Resolve(roles), ResourceType.Group, ResourceAction.Manage) == Scope.KurinWide;

    /// <summary>Whether the roles grant group leadership at any scope (Виховник or higher).</summary>
    public static bool GrantsGroupLeadership(IEnumerable<string> roles) =>
        WidestScope(Resolve(roles), ResourceType.Group, ResourceAction.Update) is not null;

    /// <summary>Whether the roles may open a planning session. Creation has no existing resource to scope against.</summary>
    public static bool GrantsPlanningAuthoring(IEnumerable<string> roles) =>
        WidestScope(Resolve(roles), ResourceType.PlanningSession, ResourceAction.Create) is not null;

    /// <summary>The widest scope at which <paramref name="permissions"/> grants (resource, action), if any.</summary>
    public static Scope? WidestScope(
        IEnumerable<PermissionModel> permissions,
        ResourceType resource,
        ResourceAction action)
    {
        Scope? widest = null;
        foreach (var permission in permissions)
        {
            if (permission.Resource != resource || permission.Action != action)
            {
                continue;
            }

            if (widest is null || permission.Scope > widest)
            {
                widest = permission.Scope;
            }
        }

        return widest;
    }

    private static void AddBodyExceptHead(
        HashSet<(LeadershipType, OfficeRole)> assignable,
        LeadershipType type,
        OfficeRole head)
    {
        foreach (var office in LeadershipOfficeRules.Grouping[type].Where(office => office != head))
        {
            assignable.Add((type, office));
        }
    }
}
