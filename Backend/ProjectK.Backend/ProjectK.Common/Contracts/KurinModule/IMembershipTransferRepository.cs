using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.KurinModule;

namespace ProjectK.Common.Contracts.KurinModule;

public interface IMembershipTransferRepository : IBaseEntityRepository<MembershipTransfer>
{
    /// <summary>One request, tracked, or null.</summary>
    Task<MembershipTransfer?> GetAsync(Guid membershipRequestKey, CancellationToken cancellationToken = default);

    /// <summary>Every request a kurin sent or received, newest first.</summary>
    Task<IReadOnlyList<MembershipTransfer>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The asking kurin's requests about one person that still wait for an answer.</summary>
    Task<IReadOnlyList<MembershipTransfer>> GetPendingAsync(Guid memberKey, Guid toKurinKey, CancellationToken cancellationToken = default);

    /// <summary>The open requests the person answers for themselves, newest first.</summary>
    Task<IReadOnlyList<MembershipTransfer>> GetOpenForMemberAsync(Guid memberKey, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>How many requests to this kurin still wait for its answer and have not lapsed.</summary>
    Task<int> CountOpenToAnswerAsync(Guid fromKurinKey, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>The requests about one person that still wait for the answer of the kurin they stand in, tracked.</summary>
    Task<IReadOnlyList<MembershipTransfer>> GetPendingFromAsync(Guid memberKey, Guid fromKurinKey, CancellationToken cancellationToken = default);
}
