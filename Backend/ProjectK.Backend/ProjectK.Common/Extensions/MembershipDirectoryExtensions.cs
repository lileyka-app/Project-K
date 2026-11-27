using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.Common.Extensions;

/// <summary>Reads over <see cref="IMembershipDirectory"/> that pick the query for the caller.</summary>
public static class MembershipDirectoryExtensions
{
    /// <summary>One read either way: the selection, or the whole kurin when the selection is null.</summary>
    public static Task<IReadOnlyCollection<KurinMemberModel>> ReadMembersAsync(
        this IMembershipDirectory memberships,
        Guid kurinKey,
        MemberSelectionModel? selection,
        CancellationToken cancellationToken)
        => selection is null
            ? memberships.GetMembersInKurinAsync(kurinKey, cancellationToken)
            : memberships.GetMembersInKurinAsync(kurinKey, selection, cancellationToken);
}
