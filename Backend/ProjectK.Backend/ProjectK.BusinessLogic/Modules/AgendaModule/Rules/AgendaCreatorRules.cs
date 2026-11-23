using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Rules;

/// <summary>
/// Who an agenda page names as an author or a mover, and the names the members give them.
/// </summary>
internal static class AgendaCreatorRules
{
    /// <summary>
    /// The members' names by the account they sign in with — the cheap first pass that
    /// <c>AgendaCreatorService</c> fills in. An empty account key is never an author, so it is left out.
    /// </summary>
    public static IReadOnlyDictionary<Guid, string> FromMembers(IEnumerable<MemberSummaryModel> members)
        => MemberSummaryRules.ByAccount(members.Where(member => member.UserKey != Guid.Empty));

    /// <summary>Authors, and whoever last moved a target or a part, or archived — the board names them all.</summary>
    public static IEnumerable<Guid> AccountsNamedBy(IEnumerable<AgendaItem> items) =>
        items
            .SelectMany(item => item.Assignments
                .SelectMany(a => a.Progress.Select(p => (Guid?)p.ChangedByUserKey).Append(a.StatusChangedByUserKey))
                .Where(key => key.HasValue)
                .Select(key => key!.Value)
                .Append(item.CreatedByUserKey)
                .Concat(item.ArchivedByUserKey is { } archivedBy ? [archivedBy] : []))
            .Where(key => key != Guid.Empty)
            .Distinct();
}
