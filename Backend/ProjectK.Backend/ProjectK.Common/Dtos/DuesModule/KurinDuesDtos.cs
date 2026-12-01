using ProjectK.Common.Enums.DuesModule;

namespace ProjectK.Common.Dtos.DuesModule;

public sealed record DuesArticleDto
{
    public required string Name { get; init; }
    public required DuesRecipient Recipient { get; init; }
    public required decimal Amount { get; init; }
    public required decimal ReducedAmount { get; init; }
}

/// <summary>A гурток whose box the caller may open.</summary>
public sealed record DuesGroupLinkDto
{
    public required Guid GroupKey { get; init; }
    public required string GroupName { get; init; }
}

/// <summary>A tag of the kurin, as the dues screens name and colour it.</summary>
public sealed record DuesTagDto
{
    public required Guid TagKey { get; init; }
    public required string Name { get; init; }
    public required string ColorHex { get; init; }
}

/// <summary>A гурток's transfer to the kurin, as the kurin sees it.</summary>
public sealed record DuesTransferDto
{
    public required Guid DuesEntryKey { get; init; }
    public required Guid GroupKey { get; init; }
    public required string GroupName { get; init; }
    public required decimal Amount { get; init; }
    public required DuesPaymentMethod Method { get; init; }
    public required DateOnly OccurredOn { get; init; }
    public required string? CollectedByName { get; init; }
    public required string? Note { get; init; }
    public required bool IsReceived { get; init; }
    public required DateTime? ReceivedAtUtc { get; init; }
    public required string? ReceivedByName { get; init; }
}

/// <summary>A гурток's whole box in one read: who owes what, what happened, what is in the box.</summary>
public sealed record GroupDuesDto
{
    public required Guid GroupKey { get; init; }
    public required Guid KurinKey { get; init; }
    public required string GroupName { get; init; }

    /// <summary>ISO 4217 code of what the amounts are counted in: the край's currency.</summary>
    public required string Currency { get; init; }
    /// <summary>How the край writes numbers, such as uk-UA.</summary>
    public required string NumberLocale { get; init; }
    /// <summary>Where the край's kurins hand the вкладка up: stanytsia, krai or both.</summary>
    public required string Upstream { get; init; }

    /// <summary>The пільги of the край the гурток may give.</summary>
    public required IReadOnlyList<KraiConcessionDto> KraiConcessions { get; init; }

    public required QuarterDto CurrentQuarter { get; init; }

    /// <summary>The пластові роки the table can show, newest first, each with its four quarters.</summary>
    public required IReadOnlyList<PlastYearDto> Years { get; init; }

    public required IReadOnlyList<KurinDuesRateDto> KurinRates { get; init; }
    public required IReadOnlyList<GroupDuesRateDto> GroupRates { get; init; }

    public required IReadOnlyList<DuesAccountDto> Accounts { get; init; }

    /// <summary>The kurin's tags, for naming and filtering the register by them.</summary>
    public required IReadOnlyList<DuesTagDto> Tags { get; init; }
    public required IReadOnlyList<DuesEntryDto> Entries { get; init; }

    public required CashBoxDto Box { get; init; }
    public required DuesHandoverDto Handover { get; init; }

    /// <summary>Everyone in the kurin, for "who collected" and the like.</summary>
    public required IReadOnlyList<DuesMemberDto> People { get; init; }

    public required DuesViewerDto Viewer { get; init; }
}

/// <summary>
/// The kurin's side of the вкладка in one read: its own box, what each гурток owes up and has handed
/// over, the transfers waiting to be confirmed, and its own operations.
/// </summary>
public sealed record KurinDuesDto
{
    public required Guid KurinKey { get; init; }
    /// <summary>ISO 4217 code of what the amounts are counted in: the край's currency.</summary>
    public required string Currency { get; init; }
    /// <summary>How the край writes numbers, such as uk-UA.</summary>
    public required string NumberLocale { get; init; }
    /// <summary>Where the край's kurins hand the вкладка up: stanytsia, krai or both.</summary>
    public required string Upstream { get; init; }
    public required QuarterDto CurrentQuarter { get; init; }

    /// <summary>When the вкладка falls due: наперед (the running quarter is owed) or за пройдений квартал.</summary>
    public required DuesChargeTiming ChargeTiming { get; init; }
    public required IReadOnlyList<PlastYearDto> Years { get; init; }
    public required IReadOnlyList<KurinDuesRateDto> Rates { get; init; }

    /// <summary><c>ToForward</c> here is what still has to go to the станиця and the край; <c>InTransit</c> — handed over by гуртки, not yet confirmed.</summary>
    public required CashBoxDto Box { get; init; }

    /// <summary>Of <c>Box.ToForward</c>, what is the станиця's.</summary>
    public required decimal ToStanytsia { get; init; }

    /// <summary>Of <c>Box.ToForward</c>, what is the край's.</summary>
    public required decimal ToKrai { get; init; }

    public required decimal SentToStanytsia { get; init; }
    public required decimal SentToKrai { get; init; }

    public required IReadOnlyList<KurinGroupHandoverDto> Groups { get; init; }

    /// <summary>A senior kurin has no гуртки: each person's account is in the kurin's own box.</summary>
    public required bool IsSenior { get; init; }

    /// <summary>The personal accounts in the kurin's own box — the treasurer's register of a senior kurin.</summary>
    public required IReadOnlyList<DuesAccountDto> Accounts { get; init; }

    /// <summary>The kurin's tags, for its rates and for naming and filtering the register.</summary>
    public required IReadOnlyList<DuesTagDto> Tags { get; init; }

    /// <summary>The пільги of the край the kurin may give, for its own accounts.</summary>
    public required IReadOnlyList<KraiConcessionDto> KraiConcessions { get; init; }

    public required IReadOnlyList<DuesTransferDto> Transfers { get; init; }

    /// <summary>
    /// Quarter by quarter, what every гурток owes up for its youth and what of it the youth have paid —
    /// the kurin's view of the same table each гурток keeps. Oldest quarter first.
    /// </summary>
    public required IReadOnlyList<KurinDuesQuarterDto> Quarters { get; init; }

    /// <summary>The kurin's own operations — not the гуртки's.</summary>
    public required IReadOnlyList<DuesEntryDto> Entries { get; init; }

    public required IReadOnlyList<DuesMemberDto> People { get; init; }
    public required KurinDuesViewerDto Viewer { get; init; }
}

/// <summary>One quarter across the гуртки, with the kurin's total as one more row.</summary>
public sealed record KurinDuesQuarterDto
{
    public required QuarterDto Quarter { get; init; }
    public required IReadOnlyList<KurinDuesQuarterGroupDto> Groups { get; init; }
    public required KurinDuesQuarterGroupDto Total { get; init; }
}

/// <summary>What one гурток's youth owe up for one quarter, and how far they have paid it.</summary>
public sealed record KurinDuesQuarterGroupDto
{
    public required Guid GroupKey { get; init; }
    public required string GroupName { get; init; }

    /// <summary>Youth charged for the quarter in this гурток.</summary>
    public required int YouthCount { get; init; }

    /// <summary>The станиця, край and kurin parts the гурток has to hand up for the quarter.</summary>
    public required decimal ExpectedUp { get; init; }

    /// <summary>Of that, what the youth have paid so far.</summary>
    public required decimal CollectedUp { get; init; }

    /// <summary>What the youth still owe of it.</summary>
    public required decimal DebtUp { get; init; }

    /// <summary>The станиця part alone: what the kurin owes the станиця for this quarter's youth.</summary>
    public required decimal StanytsiaExpected { get; init; }
    public required decimal StanytsiaCollected { get; init; }

    /// <summary>The край part alone: what the kurin owes the край for this quarter's youth.</summary>
    public required decimal KraiExpected { get; init; }
    public required decimal KraiCollected { get; init; }
}

/// <summary>One стаття of the вкладка: its name, where the money goes, and what it costs.</summary>
public sealed class DuesArticleRequest
{
    public string Name { get; set; } = string.Empty;
    public DuesRecipient Recipient { get; set; }
    public decimal Amount { get; set; }

    /// <summary>With a пільга. Left out, it is the full amount.</summary>
    public decimal? ReducedAmount { get; set; }
}

public sealed class SetDuesTransferReceivedRequest
{
    public bool IsReceived { get; set; }
}

/// <summary>Body of <c>PUT api/kurin/{kurinKey}/dues/settings</c>.</summary>
public sealed class SetKurinDuesSettingsRequest
{
    public DuesChargeTiming ChargeTiming { get; set; }
}
