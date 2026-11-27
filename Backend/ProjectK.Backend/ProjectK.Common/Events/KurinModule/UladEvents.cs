using ProjectK.Common.Contracts.Shared;

namespace ProjectK.Common.Events.KurinModule;

/// <summary>An administrator settled a kurin's request to change its гілки.</summary>
/// <param name="Branches">What the kurin has now when approved, what it asked for when not.</param>
public sealed record UladChangeReviewed(
    Guid KurinBranchRequestKey,
    Guid KurinKey,
    bool Approved,
    string Branches,
    Guid RequesterUserKey,
    Guid? ActorUserKey) : IDomainEvent;

/// <summary>
/// A senior kurin asked the administrators to change its гілки. Carries the wording of both sides,
/// «Сторожі Горган» · 5-й курінь УСП and «5-й курінь УСП · 20-й курінь УПС», so whoever tells
/// the administrators does not have to read the kurin back.
/// </summary>
public sealed record UladChangeSubmitted(
    Guid KurinBranchRequestKey,
    Guid KurinKey,
    string Kurin,
    string Wanted,
    Guid ActorUserKey) : IDomainEvent;
