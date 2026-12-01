using ProjectK.Common.Contracts.Shared;

namespace ProjectK.Common.Events.MemberModule;

/// <summary>An award was looked at and either stands or does not.</summary>
public sealed record MemberAwardReviewed(
    Guid MemberAwardKey,
    Guid MemberKey,
    Guid MemberUserKey,
    bool IsApproved,
    Guid? ActorUserKey) : IDomainEvent;

/// <summary>An award was put forward and is waiting for the провід to look at it.</summary>
public sealed record MemberAwardSubmitted(
    Guid MemberAwardKey,
    Guid MemberKey,
    string MemberName,
    Guid KurinKey,
    Guid? GroupKey,
    Guid? ActorUserKey) : IDomainEvent;
