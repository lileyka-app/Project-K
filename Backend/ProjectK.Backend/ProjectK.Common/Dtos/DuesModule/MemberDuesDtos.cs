using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.DuesModule;
using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Dtos.DuesModule;

public sealed record DuesAccountDto
{
    public required Guid MembershipKey { get; init; }
    public required Guid MemberKey { get; init; }
    public required string FullName { get; init; }

    /// <summary>A пластунка: her standing reads «переведена», «вибула».</summary>
    public bool IsPlastunka { get; init; }
    public required DuesAccountStanding Standing { get; init; }
    public required bool IsConcessionNow { get; init; }

    /// <summary>The kurin's tags on the person that the viewer may see.</summary>
    public required IReadOnlyList<Guid> TagKeys { get; init; }

    /// <summary>What the running quarter costs the person where they stand now; null once they left.</summary>
    public required decimal? RateNow { get; init; }

    /// <summary>The tag whose rate the person pays now, in a kurin without гуртки; null for the rate for everyone.</summary>
    public required Guid? RateTagKey { get; init; }

    /// <summary>The пільги of the край given to the person, newest first.</summary>
    public required IReadOnlyList<DuesConcessionGrantDto> Grants { get; init; }

    public required IReadOnlyList<DuesAccountQuarterDto> Quarters { get; init; }
    public required decimal Charged { get; init; }
    public required decimal Payments { get; init; }
    public required decimal Balance { get; init; }
}

public sealed record DuesAccountQuarterDto
{
    public required QuarterDto Quarter { get; init; }
    public required DuesAmountDto Charged { get; init; }
    public required DuesAmountDto Paid { get; init; }
    public required decimal Balance { get; init; }
    public required bool IsConcession { get; init; }

    /// <summary>The пільга of the край that set this quarter's amount, if one did.</summary>
    public required string? ConcessionName { get; init; }
}

public sealed record DuesMemberDto
{
    public required Guid MemberKey { get; init; }
    public required string FullName { get; init; }
}

/// <summary>What the person reading may do here, so the screen offers only that.</summary>
public sealed record DuesViewerDto
{
    public required bool CanKeep { get; init; }
    public required bool CanVerify { get; init; }

    /// <summary>Whether they may set the станиця and kurin parts — the Звʼязковий and the курінний скарбник.</summary>
    public required bool CanSetKurinRates { get; init; }
}

public sealed record KurinDuesViewerDto
{
    /// <summary>May write the kurin's own operations and confirm transfers — the курінний скарбник and the Звʼязковий.</summary>
    public required bool CanKeep { get; init; }

    /// <summary>May mark a kurin operation verified — the Звʼязковий.</summary>
    public required bool CanVerify { get; init; }

    public required bool CanSetRates { get; init; }
}

public sealed record MemberDuesAccountDto
{
    /// <summary>Null for the person's account in the kurin's own box, in a kurin without гуртки.</summary>
    public required Guid? GroupKey { get; init; }
    public required string GroupName { get; init; }
    public required DuesAccountStanding Standing { get; init; }
    public required IReadOnlyList<DuesAccountQuarterDto> Quarters { get; init; }
    public required decimal Charged { get; init; }
    public required decimal Payments { get; init; }
    public required decimal Balance { get; init; }
}

/// <summary>
/// One person's вкладка in the kurin they are looked at in: what they owe or have over, by гурток
/// and by quarter, and the last operations about them. What a youth sees on their own card.
/// </summary>
public sealed record MemberDuesDto
{
    /// <summary>False when the person has never been charged here — nothing to show.</summary>
    public required bool HasAccount { get; init; }

    public required Guid KurinKey { get; init; }
    /// <summary>ISO 4217 code of what the amounts are counted in: the край's currency.</summary>
    public required string Currency { get; init; }
    /// <summary>How the край writes numbers, such as uk-UA.</summary>
    public required string NumberLocale { get; init; }
    public required QuarterDto CurrentQuarter { get; init; }

    /// <summary>Across every гурток of this kurin: negative is debt, positive a surplus.</summary>
    public required decimal Balance { get; init; }

    /// <summary>
    /// What keeps the person in the kurin: unpaid quarters already behind them. The running quarter is
    /// not in it — the quarter someone is released in is not charged. Zero when they may be released.
    /// </summary>
    public required decimal OwedToLeave { get; init; }

    /// <summary>What the current quarter costs them in the гурток they stand in now; null when they stand in none.</summary>
    public required DuesAmountDto? QuarterRate { get; init; }
    public required bool IsConcessionNow { get; init; }

    /// <summary>The край's пільги the person holds this quarter.</summary>
    public required IReadOnlyList<string> ConcessionNamesNow { get; init; }

    public required Guid? CurrentGroupKey { get; init; }
    public required string? CurrentGroupName { get; init; }

    /// <summary>Whether the viewer may open the гурток's box — a youth may not, their keepers may.</summary>
    public required bool CanOpenGroupDues { get; init; }

    public required IReadOnlyList<MemberDuesAccountDto> Accounts { get; init; }

    /// <summary>The latest operations about this person, newest first.</summary>
    public required IReadOnlyList<DuesEntryDto> Entries { get; init; }

    /// <summary>
    /// The person's вкладка in their other kurins, one line each. Only on their own card: another
    /// kurin's box is that kurin's business, and its keepers here have no say in it.
    /// </summary>
    public required IReadOnlyList<MemberDuesElsewhereDto> Elsewhere { get; init; }
}

/// <summary>What the person owes or has over in one of their other kurins, named by their own line there.</summary>
public sealed record MemberDuesElsewhereDto
{
    public required Guid KurinKey { get; init; }
    public required int? KurinNumber { get; init; }
    public required string? KurinNamedAfter { get; init; }
    /// <summary>The person's own line in that kurin: УПС for a сеніор in a kurin of both senior гілки.</summary>
    public required Ulad Branch { get; init; }
    public required IReadOnlyList<KurinNumberingDto> Numbering { get; init; }
    public required string Currency { get; init; }
    public required string NumberLocale { get; init; }
    /// <summary>Negative is debt, positive a surplus.</summary>
    public required decimal Balance { get; init; }
}

/// <summary>The person's вкладка in one kurin: what they owe or have over, and what this quarter costs.</summary>
public sealed record MyDuesDto
{
    public required MyKurinRefDto Kurin { get; init; }
    public required string? GroupName { get; init; }
    /// <summary>ISO 4217 code of what the amounts are counted in: the край's currency.</summary>
    public required string Currency { get; init; }
    /// <summary>How the край writes numbers, such as uk-UA.</summary>
    public required string NumberLocale { get; init; }
    public required int QuarterYear { get; init; }
    public required int QuarterNumber { get; init; }
    /// <summary>Across every гурток of the kurin: negative is debt, positive a surplus.</summary>
    public required decimal Balance { get; init; }
    /// <summary>What the running quarter costs them; null when they stand in no гурток.</summary>
    public required decimal? QuarterRate { get; init; }
    public required bool IsConcession { get; init; }

    /// <summary>The край's пільги the person holds this quarter.</summary>
    public required IReadOnlyList<string> ConcessionNames { get; init; }
}
