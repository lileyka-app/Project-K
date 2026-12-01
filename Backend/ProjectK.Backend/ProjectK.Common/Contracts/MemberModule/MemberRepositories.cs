using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.MemberModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Models.MemberModule;

namespace ProjectK.Common.Contracts.MemberModule;

public interface IMemberAwardRepository : IBaseEntityRepository<MemberAward>
{
    Task<IReadOnlyCollection<MemberAward>> GetByMemberKeyAsync(Guid memberKey, CancellationToken cancellationToken = default);
    Task<MemberAward?> GetByMemberAndLevelAsync(Guid memberKey, MemberAwardLevel level, CancellationToken cancellationToken = default);
}

public interface IMemberCardShareRepository : IBaseEntityRepository<MemberCardShare>
{
    Task<MemberCardShare?> GetForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);

    Task<MemberCardShare?> GetByLinkTokenAsync(string linkToken, CancellationToken cancellationToken = default);
}

public interface IMemberLifeEntryRepository : IBaseEntityRepository<MemberLifeEntry>
{
    /// <summary>The person's entries, oldest first, untracked.</summary>
    Task<IReadOnlyList<MemberLifeEntry>> GetForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>One of the person's entries to change or remove, tracked; null when it is not theirs.</summary>
    Task<MemberLifeEntry?> GetOwnAsync(Guid memberKey, Guid entryKey, CancellationToken cancellationToken = default);
}

public interface IMemberRepository : IBaseEntityRepository<Member>
{
    /// <summary>These people, untracked and without their collections; someone who does not exist is absent.</summary>
    Task<IReadOnlyList<Member>> GetManyAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);
    Task<Member?> GetByUserKeyAsync(Guid userKey, CancellationToken cancellationToken = default);
    // Narrow reads for handlers that only need one field — avoids loading the full
    // Include graph of GetByKeyAsync just to read a single key. Null means no such member.
    Task<Guid?> GetUserKeyByMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);

    // Summary projections for IMemberDirectory: other modules read people through the contract,
    // and none of them needs the entity graph these narrow reads replace.
    Task<MemberSummaryModel?> GetSummaryByKeyAsync(Guid memberKey, CancellationToken cancellationToken = default);
    Task<MemberSummaryModel?> GetSummaryByUserKeyAsync(Guid userKey, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<MemberSummaryModel>> GetAllSummariesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<MemberSummaryModel>> GetSummariesByKeysAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>The person a public code names, with how many kurins they currently belong to.</summary>
    Task<MemberCardModel?> GetCardByPublicIdAsync(string publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the member exists and which account it is linked to. The account flow asks this
    /// before it writes anything, and would otherwise load the whole graph for two fields.
    /// Null means no such member.
    /// </summary>
    Task<MemberAccountLinkModel?> GetAccountLinkAsync(Guid memberKey, CancellationToken cancellationToken = default);
    Task<Member?> GetTrackedByUserKeyAsync(Guid userKey, CancellationToken cancellationToken = default);
    Task<Member?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// People who might already be someone in an imported roster: anyone carrying one of these
    /// addresses or phone numbers, or one of these surnames. Deliberately wider than the answer —
    /// a surname is not a match on its own, and the caller narrows it by name and birthday. The
    /// point is to ask once instead of once per row.
    /// </summary>
    Task<IReadOnlyCollection<MemberIdentityModel>> FindPossibleMatchesAsync(
        IReadOnlyCollection<string> emails,
        IReadOnlyCollection<string> phoneNumbers,
        IReadOnlyCollection<string> lastNames,
        CancellationToken cancellationToken = default);

    #region PlastLevelHistory Methods

    /// <summary>The ступені of these people that wait for confirmation, in one query.</summary>
    Task<IReadOnlyCollection<WaitingLevelModel>> GetWaitingLevelsAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);

    #endregion

    #region LeadershipHistory Methods

    #endregion
}

public interface IMemberWarningRepository : IBaseEntityRepository<MemberWarning>
{
    Task<IReadOnlyCollection<MemberWarning>> GetByMemberKeyAsync(Guid memberKey, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<MemberWarning>> GetActiveByMemberKeyAsync(Guid memberKey, DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<MemberWarning?> GetActiveByMemberAndLevelAsync(Guid memberKey, MemberWarningLevel level, DateTime nowUtc, CancellationToken cancellationToken = default);
    /// <summary>Every пересторога a kurin issued that stands at <paramref name="nowUtc"/>, untracked.</summary>
    Task<IReadOnlyCollection<MemberWarning>> GetActiveByKurinKeyAsync(Guid kurinKey, DateTime nowUtc, CancellationToken cancellationToken = default);
    Task<int> ExpireActiveWarningsAsync(DateTime nowUtc, CancellationToken cancellationToken = default);
}
