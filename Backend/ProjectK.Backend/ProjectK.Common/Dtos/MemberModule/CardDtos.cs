using System.Text.Json.Serialization;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Dtos.MemberModule;

/// <summary>
/// Whether a person may share their card, and how much of it. Someone 18 or older decides alone;
/// anyone younger, or with no date of birth, only as far as every kurin they stand in allows.
/// </summary>
public sealed record CardAllowanceDto(bool MayShare, bool IsAdult, [property: JsonConverter(typeof(JsonNumberEnumConverter<CardField>))] CardField MaxFields, bool MayLink);

/// <summary>A QR and the address behind it; <see cref="ExpiresAtUtc"/> is set when it stops working.</summary>
public sealed record CardCodeDto(string Url, string QrCode, DateTime? ExpiresAtUtc);

/// <summary>The person's own view of their card: what they may do, what they chose, and how it looks.</summary>
public sealed record MyCardDto(
    CardAllowanceDto Allowance,
    [property: JsonConverter(typeof(JsonNumberEnumConverter<CardField>))] CardField Fields,
    string? LinkUrl,
    DateTime? LinkIssuedAtUtc,
    PublicCardDto Preview);

/// <summary>
/// One confirmed відзначення: an УПЮ one has <see cref="Level"/> 1 to 4 and its picture by level, a
/// senior one the catalogue's title and picture. <see cref="Ulad"/> is where it was earned —
/// <c>UPYu</c>, <c>USP</c> or <c>UPS</c> — or null for a senior one the catalogue gives to both.
/// </summary>
public sealed record PublicCardAwardDto(int? Level, string Title, string? ImageUrl, DateTime DateAcquired, string? Ulad);

public sealed record PublicCardBadgeDto(string Title, string? ImagePath, DateTime? ConfirmedAtUtc);

/// <summary>
/// A card as anyone may see it: the name and only the parts the person chose and was allowed to
/// show. A part left out is null, not empty — empty means shown, but nothing there yet. The ступінь
/// comes with the catalogue's picture of it, as the відзначення and вмілості come with theirs.
/// </summary>
public sealed record PublicCardDto(
    string FullName,
    string? PhotoUrl,
    IReadOnlyList<PublicCardKurinDto>? Kurins,
    string? Level,
    string? LevelImageUrl,
    IReadOnlyList<PublicCardAwardDto>? Awards,
    IReadOnlyList<PublicCardBadgeDto>? Badges,
    IReadOnlyList<PublicCardProbeDto>? Probes,
    DateTime? CheckedAtUtc);

public sealed record PublicCardKurinDto(int? Number, string? NamedAfter, string? GroupName, IReadOnlyList<KurinNumberingDto> Branches);

public sealed record PublicCardProbeDto(string Title, DateTime? VerifiedAtUtc);

/// <summary>Body of <c>PUT api/me/card/fields</c>.</summary>
public sealed record CardFieldsRequest(CardField Fields);
