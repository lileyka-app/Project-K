using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Common.Events.AgendaModule;

/// <summary>An item people are already assigned to was edited.</summary>
public sealed record AgendaItemChanged(
    Guid AgendaItemKey,
    Guid KurinKey,
    AgendaItemKind Kind,
    string Title,
    IReadOnlyCollection<Guid> RecipientUserKeys,
    Guid ActorUserKey) : IDomainEvent;

/// <summary>An item was removed, and the people it was assigned to should stop expecting it.</summary>
public sealed record AgendaItemRemoved(
    Guid AgendaItemKey,
    Guid KurinKey,
    AgendaItemKind Kind,
    string Title,
    IReadOnlyCollection<Guid> RecipientUserKeys,
    Guid ActorUserKey) : IDomainEvent;

/// <summary>
/// A task moved on the board. Only the person who raised it is told, so the event names them rather
/// than a list.
/// </summary>
public sealed record AgendaItemStatusChanged(
    Guid AgendaItemKey,
    Guid KurinKey,
    AgendaItemKind Kind,
    string Title,
    AgendaItemStatus Status,
    Guid CreatorUserKey,
    Guid ActorUserKey) : IDomainEvent;
