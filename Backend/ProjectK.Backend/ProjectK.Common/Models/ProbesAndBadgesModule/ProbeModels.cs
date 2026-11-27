using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;

namespace ProjectK.Common.Models.ProbesAndBadgesModule;

/// <summary>
/// What the probes and вмілості module knows was earned in one kurin — the facts точкування
/// prices. Read whole, kurin by kurin, so the score needs one call and not one per person.
/// </summary>
public sealed record KurinProgressFactsModel(
    IReadOnlyCollection<BadgeConfirmedModel> Badges,
    IReadOnlyCollection<ProbePointSignedModel> ProbePoints,
    IReadOnlyCollection<ProbeClosedModel> Probes)
{
    public static KurinProgressFactsModel Empty { get; } = new([], [], []);
}

/// <summary>
/// Where a person stands in the programme: <paramref name="Edition"/> is null for the unnamed edition.
/// </summary>
/// <param name="ProbeTitle">The probe that places them, as the catalogue names it.</param>
/// <param name="IsBound">True when they closed it and it lies past the first place: they finish its
/// edition. False when it is only under way: they move with their гурток, and the probe stops
/// showing in their line while its signatures stay in the Журнал дій.</param>
public sealed record MemberProbeEditionModel(Guid MemberKey, string? Edition, string ProbeTitle, bool IsBound);

/// <summary>
/// Everything the звіт куреня prints about one person's progress: the проби as far as they went
/// and the вмілості confirmed. Only what is printed — a draft or a rejected вмілість
/// is not in it.
/// </summary>
public sealed record MemberProgressDetailModel(
    IReadOnlyList<ProbeProgressDetailModel> Probes,
    IReadOnlyList<BadgeConfirmedDetailModel> ConfirmedBadges)
{
    public static MemberProgressDetailModel Empty { get; } = new([], []);
}

/// <summary>A quarter of вкладка that one membership closed with nothing owed, and the day it closed.</summary>
public sealed record PaidQuarterModel(Guid MembershipKey, int QuarterIndex, DateOnly LastDay);

/// <summary>A whole проба verified for someone of the kurin, and when.</summary>
public sealed record ProbeClosedModel(Guid MemberKey, string ProbeId, DateTime ClosedAtUtc);

/// <summary>
/// A probe. <see cref="Points"/> are its own points or, when it has none, every point of its
/// sections in order: progress is recorded against those ids.
/// </summary>
public sealed record ProbeModel(
    string Id,
    string Title,
    IReadOnlyList<ProbePointDto> Points,
    IReadOnlyList<ProbeSectionDto>? Sections = null)
{
    /// <summary>
    /// The edition of the programme the probe belongs to, e.g. "upyu-2026"; null for the probes
    /// every kurin has walked since before editions were named.
    /// </summary>
    public string? Edition { get; init; }

    /// <summary>
    /// The name the catalogue gives <see cref="Edition"/> for people, e.g. "Оновлена проба (2026)";
    /// null for the unnamed edition and for an edition the catalogue names nowhere.
    /// </summary>
    public string? EditionTitle { get; init; }

    /// <summary>The probe's place in its edition: probes are opened one after another by it.</summary>
    public int Order { get; init; }

    /// <summary>The catalogue's code of the край the probe belongs to; empty when it names none.</summary>
    public string KraiCode { get; init; } = string.Empty;

    /// <summary>"approved" or "trial", as the catalogue says; retired probes never reach Lilejka.</summary>
    public string StatusCode { get; init; } = string.Empty;
}

/// <summary>A point of a проба signed off for someone of the kurin, and when.</summary>
public sealed record ProbePointSignedModel(Guid MemberKey, string ProbeId, string PointId, DateTime SignedAtUtc);

/// <summary>One проба with the names the звіт prints: who closed it and who verified it.</summary>
public sealed record ProbeProgressDetailModel(
    string ProbeId,
    ProbeProgressStatus Status,
    DateTime? CompletedAtUtc,
    string? CompletedByName,
    DateTime? VerifiedAtUtc,
    string? VerifiedByName);

/// <summary>A пересторога in force: whose, what level, since when.</summary>
public sealed record WarningModel(Guid MemberKey, MemberWarningLevel Level, DateTime IssuedAtUtc);
