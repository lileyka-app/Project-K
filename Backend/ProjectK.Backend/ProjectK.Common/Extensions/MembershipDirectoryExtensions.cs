using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.Common.Extensions;

/// <summary>Reads over <see cref="IMembershipDirectory"/> that pick the query for the caller.</summary>
public static class MembershipDirectoryExtensions
{
    /// <summary>One read either way: the selection, or the whole kurin when the selection is null.</summary>
    public static Task<IReadOnlyCollection<KurinPersonModel>> ReadPeopleAsync(
        this IMembershipDirectory memberships,
        Guid kurinKey,
        MemberSelectionModel? selection,
        CancellationToken cancellationToken)
        => selection is null
            ? memberships.GetPeopleInKurinAsync(kurinKey, cancellationToken)
            : memberships.GetPeopleInKurinAsync(kurinKey, selection, cancellationToken);
}
