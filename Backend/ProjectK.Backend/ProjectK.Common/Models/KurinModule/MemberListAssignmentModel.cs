namespace ProjectK.Common.Models.KurinModule;

/// <summary>
/// A закріплення за гуртком of a person on a roster, in the roster's kurin, revoked ones included:
/// whether it still counts is the reader's question, not the read's.
/// </summary>
public sealed record MemberListAssignmentModel(string GroupName, Guid GroupKurinKey, DateTime? RevokedAtUtc);
