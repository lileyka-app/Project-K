using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>The danger zone as the server holds it.</summary>
/// <param name="Ticket">Sent back in <c>X-Archive-Danger</c> with every deletion; kept in the page's memory only.</param>
/// <param name="ExpiresAtUtc"></param>
/// <param name="DeletionsLeft"></param>
public sealed record ArchiveDangerZoneDto(string Ticket, DateTime ExpiresAtUtc, int DeletionsLeft);

/// <summary>What is left of the danger zone after one deletion.</summary>
/// <param name="DeletionsLeft">What the ticket still allows; at zero the zone has ended.</param>
public sealed record ArchiveDeletionDto(int DeletionsLeft);

/// <summary>One stretch a membership spent in a гурток.</summary>
/// <param name="GroupKey"></param>
/// <param name="GroupName">Null once the гурток is deleted for good.</param>
/// <param name="From">Null for a stretch already running when the record began.</param>
/// <param name="To"></param>
public sealed record ArchivedGroupPeriodDto(Guid GroupKey, string? GroupName, DateOnly? From, DateOnly? To);

/// <summary>A membership that has ended, as the archive lists it.</summary>
/// <param name="MembershipKey"></param>
/// <param name="MemberKey"></param>
/// <param name="MemberName"></param>
/// <param name="Kind"></param>
/// <param name="JoinedOn"></param>
/// <param name="LeftOn"></param>
/// <param name="Groups">The гуртки it passed through; known from release 1.4.</param>
/// <param name="CanCorrect"></param>
/// <param name="IsOwn"></param>
public sealed record ArchivedMembershipDto(
    Guid MembershipKey,
    Guid MemberKey,
    string MemberName,
    MembershipKind Kind,
    DateOnly JoinedOn,
    DateOnly LeftOn,
    IReadOnlyList<ArchivedGroupPeriodDto> Groups,
    bool CanCorrect,
    bool IsOwn);

/// <summary>A role someone held, as the archive lists it.</summary>
/// <param name="HistoryKey"></param>
/// <param name="Type"></param>
/// <param name="Role"></param>
/// <param name="MemberKey"></param>
/// <param name="MemberName"></param>
/// <param name="StartDate"></param>
/// <param name="EndDate">Null while it is held; a current holding is changed on the провід, not here.</param>
/// <param name="GroupKey"></param>
/// <param name="GroupName"></param>
/// <param name="GroupDissolved"></param>
/// <param name="CanCorrect">Whether the viewer may correct it: a former holding, within reach, not their own.</param>
/// <param name="IsOwn">The viewer's own holding: never corrected nor deleted by them.</param>
/// <param name="IsPlastunka">The holder is a пластунка: her role reads in the feminine form.</param>
public sealed record ArchivedOfficeDto(
    Guid HistoryKey,
    LeadershipType Type,
    OfficeRole Role,
    Guid MemberKey,
    string MemberName,
    DateOnly StartDate,
    DateOnly? EndDate,
    Guid? GroupKey,
    string? GroupName,
    bool GroupDissolved,
    bool CanCorrect,
    bool IsOwn,
    bool IsPlastunka = false);

public sealed record DissolvedGroupDto(Guid GroupKey, string Name, DateOnly DissolvedOn);

/// <summary>
/// Someone who used to belong to a kurin, as that kurin is allowed to remember them.
/// <para>
/// Deliberately thin. A former member is not in the роздача of the kurin any more, so their address,
/// school, contacts and everything they have done since are none of its business — what it keeps is
/// that this person was here, in this гурток, between these dates, and enough of a name to recognise
/// them by when deciding to take them back.
/// </para>
/// </summary>
public sealed record FormerMemberDto(
    Guid MemberKey,
    string FirstName,
    string? MiddleName,
    string LastName,
    Guid? GroupKey,
    string? GroupName,
    DateTime JoinedAtUtc,
    DateTime LeftAtUtc,
    bool IsPlastunka = false);

/// <summary>
/// A former member and the kurins they stand in now, named only by number. Empty when they stand
/// nowhere: then the kurin takes them back without asking anyone.
/// </summary>
public sealed record FormerMemberStandingDto(FormerMemberDto Former, IReadOnlyList<MembershipTransferKurinDto> StandsIn, MembershipTransferOptionsDto Offer);

/// <summary>The kurin's archive, as far as the viewer reaches it.</summary>
/// <param name="Offices">Every holding of an office, current ones too, newest first.</param>
/// <param name="Memberships">The memberships that ended.</param>
/// <param name="DissolvedGroups"></param>
/// <param name="CanDelete">Whether the viewer may turn the danger zone on.</param>
public sealed record KurinArchiveDto(
    IReadOnlyList<ArchivedOfficeDto> Offices,
    IReadOnlyList<ArchivedMembershipDto> Memberships,
    IReadOnlyList<DissolvedGroupDto> DissolvedGroups,
    bool CanDelete);

/// <summary>A former membership corrected: its kind and its dates.</summary>
public sealed record CorrectArchivedMembershipRequest(MembershipKind Kind, DateOnly JoinedOn, DateOnly LeftOn);

/// <summary>A former holding corrected: its role within the same провід, and its dates.</summary>
public sealed record CorrectArchivedOfficeRequest(OfficeRole Role, DateOnly StartDate, DateOnly EndDate);

/// <summary>The account proving itself again: a password, or an authenticator or recovery code.</summary>
public sealed record EnterArchiveDangerZoneRequest(string? Password, string? Code);
