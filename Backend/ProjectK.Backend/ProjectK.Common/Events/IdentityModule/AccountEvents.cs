using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Models.MemberModule;

namespace ProjectK.Common.Events.IdentityModule;

/// <summary>
/// An invited account set its password and is in use. The member side makes sure a person stands
/// behind it: links the record that already carries the address, or opens one from what the account
/// knows. Published before the activation is saved, so the person commits with it rather than half
/// of it.
/// </summary>
public sealed record AccountActivated(MemberForAccountModel Account) : IDomainEvent;

/// <summary>
/// An account confirmed a new address. The account is the source of truth for contact details; the
/// person linked to it, if any, takes the address over.
/// </summary>
public sealed record AccountEmailChanged(Guid UserKey, string Email) : IDomainEvent;

/// <summary>An account changed its phone number; the person linked to it, if any, takes it over.</summary>
public sealed record AccountPhoneChanged(Guid UserKey, string PhoneNumber) : IDomainEvent;
