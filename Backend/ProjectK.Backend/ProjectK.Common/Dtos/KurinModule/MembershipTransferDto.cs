using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>
/// One request between kurins as either side reads it. <see cref="Status"/> is <c>Expired</c> for a
/// request still pending past its date. <see cref="OwedToLeave"/> is filled for the answering kurin
/// on a pending «перевести»: while it is above zero the request cannot be approved.
/// </summary>
public sealed record MembershipTransferDto(
    Guid MembershipRequestKey,
    MembershipTransferKind Kind,
    string Status,
    Guid MemberKey,
    string MemberName,
    MembershipTransferKurinDto? FromKurin,
    MembershipTransferKurinDto ToKurin,
    MembershipKind MembershipKind,
    DateTime CreatedAtUtc,
    DateTime ExpiresAtUtc,
    DateTime? DecidedAtUtc,
    decimal OwedToLeave);
