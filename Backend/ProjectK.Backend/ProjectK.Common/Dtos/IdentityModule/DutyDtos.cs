using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.Common.Dtos.IdentityModule;

/// <summary>
/// The «Я» page in one read: what the separate <c>api/me/*</c> reads give, each part on its own. A part
/// that could not be read is null, and only its tile says so.
/// </summary>
public sealed record MyDashboardDto
{
    public IReadOnlyList<MyEventDto>? Events { get; init; }
    public IReadOnlyList<MyTaskDto>? Tasks { get; init; }
    public IReadOnlyList<MyGroupDto>? Groups { get; init; }
    public MyGrowthDto? Growth { get; init; }
    public IReadOnlyList<MyDuesDto>? Dues { get; init; }
    public IReadOnlyList<MyScoreDto>? Score { get; init; }
    public MyDutiesDto? Duties { get; init; }
}

/// <summary>«Справи»: what waits on the person, less what they hid, and how many they hid.</summary>
public sealed record MyDutiesDto
{
    public required IReadOnlyList<MyDutyDto> Items { get; init; }
    /// <summary>Duties that wait but the person hid, unchanged since.</summary>
    public required int HiddenCount { get; init; }
}

/// <summary>One thing waiting on the person in one kurin, with enough to go straight to it.</summary>
public sealed record MyDutyDto
{
    public required MyDutyKind Kind { get; init; }
    public required MyKurinRefDto Kurin { get; init; }
    /// <summary>How many of them; one for an event.</summary>
    public required int Count { get; init; }
    /// <summary>The гурток whose box it is; null for the kurin's own box or the whole kurin.</summary>
    public Guid? GroupKey { get; init; }
    public string? GroupName { get; init; }
    /// <summary>For an event: which one and when.</summary>
    public Guid? AgendaItemKey { get; init; }
    public DateTime? OccurrenceStartUtc { get; init; }
    public string? Title { get; init; }
    /// <summary>For an event: whether the viewer marks everyone it was for, and so may say it did not take place.</summary>
    public bool CanSayNotHeld { get; init; }
    /// <summary>For a person's waiting ступені: whose card to open; the person's name is the title.</summary>
    public Guid? MemberKey { get; init; }
    /// <summary>Which duty this is, the same on every read: what hiding it names.</summary>
    public string Key { get; init; } = string.Empty;
    /// <summary>How big it is now; hidden, it comes back when this grows.</summary>
    public string Fingerprint { get; init; } = string.Empty;
}

/// <summary>Hide one duty from «Справи»: its key and fingerprint, as the duties read gave them.</summary>
public sealed class DismissDutyRequest
{
    public string Key { get; set; } = string.Empty;
    public string Fingerprint { get; set; } = string.Empty;
}
