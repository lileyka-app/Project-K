using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Events.MemberModule;

/// <summary>
/// A person's record was tied to the account they sign in with. Anything that keeps a copy of that
/// link — a membership does, so authorization never has to read the person — updates itself here.
/// </summary>
public sealed record MemberAccountLinked(Guid MemberKey, Guid UserKey) : IDomainEvent;

/// <summary>
/// A person's record says where they are placed — this kurin, this гурток. The kurin answers by
/// making its own membership say the same thing, because that row, and not the person's record, is
/// what every list and every access decision reads.
/// <para>
/// It exists only while <c>Member.KurinKey</c> does. Once placement is written by joining and
/// leaving a kurin outright, there is nothing left to mirror and this event goes with the column.
/// </para>
/// </summary>
public sealed record MemberPlaced(
    Guid MemberKey,
    Guid? UserKey,
    Guid KurinKey,
    Guid? GroupKey) : IDomainEvent;

/// <summary>
/// These people are gone from the system. Whoever keeps anything keyed by a member — progress,
/// history, assignments — clears it in response; the module that removed them does not need to know
/// who that is.
/// </summary>
public sealed record MembersRemoved(IReadOnlyCollection<Guid> MemberKeys) : IDomainEvent;

/// <summary>A пересторога was written against a member.</summary>
public sealed record MemberWarningAssigned(
    Guid MemberWarningKey,
    Guid MemberKey,
    Guid MemberUserKey,
    MemberWarningLevel Level,
    Guid? ActorUserKey) : IDomainEvent;
