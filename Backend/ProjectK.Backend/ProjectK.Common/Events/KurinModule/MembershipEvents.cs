using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Events.KurinModule;

/// <summary>
/// A person's membership in a kurin was closed: released by its Звʼязковий. Whoever counts time in the
/// kurin (the dues ledger) settles the quarter they left in.
/// </summary>
public sealed record MembershipLeft(
    Guid MembershipKey,
    Guid KurinKey,
    DateTime LeftAtUtc) : IDomainEvent;

/// <summary>
/// A person was moved from one гурток of a kurin to another, or into or out of one. Carries the old
/// гурток because the membership no longer remembers it.
/// </summary>
public sealed record MembershipMovedToGroup(
    Guid MembershipKey,
    Guid KurinKey,
    Guid? FromGroupKey,
    Guid? ToGroupKey) : IDomainEvent;

/// <summary>
/// These memberships are gone — the people behind them were removed. Raised by the kurin module
/// once it has dropped them, for whoever keys money or standing by membership rather than by person:
/// the вкладка keeps charges and payments per membership, and a row for a membership that no longer
/// exists is a nameless line in a гурток's table.
/// </summary>
public sealed record MembershipsRemoved(IReadOnlyCollection<Guid> MembershipKeys) : IDomainEvent;

/// <summary>
/// A request between kurins was answered. The asking kurin hears either way; the person hears when it
/// was approved — they now stand somewhere new.
/// </summary>
public sealed record MembershipTransferDecided(
    Guid MembershipRequestKey,
    MembershipTransferKind Kind,
    Guid MemberKey,
    Guid? MemberUserKey,
    string MemberName,
    Guid? FromKurinKey,
    Guid ToKurinKey,
    bool Approved,
    Guid? ActorUserKey) : IDomainEvent;

/// <summary>
/// A kurin asked the kurin a person stands in to let them go, or to let them stand in both. News for
/// the Звʼязковий who answers it.
/// </summary>
public sealed record MembershipTransferOpened(
    Guid MembershipRequestKey,
    MembershipTransferKind Kind,
    Guid MemberKey,
    Guid? MemberUserKey,
    string MemberName,
    Guid? FromKurinKey,
    Guid ToKurinKey,
    Guid? ActorUserKey) : IDomainEvent;
