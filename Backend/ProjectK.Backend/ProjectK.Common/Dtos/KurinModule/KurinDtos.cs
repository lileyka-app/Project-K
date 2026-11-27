using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>What one audience gets for one capability.</summary>
/// <param name="Audience">The column.</param>
/// <param name="Effective">What the kurin has now.</param>
/// <param name="Default">What it would have without its own setting.</param>
/// <param name="Locked">Whether no kurin may change the cell.</param>
public sealed record AccessPolicyCellDto(
    PolicyAudience Audience,
    CapabilityScope Effective,
    CapabilityScope Default,
    bool Locked);

public readonly record struct DateRangeDto(DateTime Start, DateTime End);

/// <summary>A kurin's «Права й видимість» as its settings page shows it.</summary>
/// <param name="Audiences">The columns, in order.</param>
/// <param name="Capabilities">The rows, in order.</param>
public sealed record KurinAccessPolicyDto(
    IReadOnlyList<PolicyAudience> Audiences,
    IReadOnlyList<KurinCapabilityDto> Capabilities);

/// <summary>One row of the policy.</summary>
/// <param name="Key">The capability.</param>
/// <param name="Group">The section it sits in.</param>
/// <param name="YouthConfigurable">Whether the Youth column may be changed on this row.</param>
/// <param name="Reaches">The reaches a cell of this row may hold, narrowest first.</param>
/// <param name="Cells">One cell per audience, in column order.</param>
public sealed record KurinCapabilityDto(
    KurinCapability Key,
    CapabilityGroup Group,
    bool YouthConfigurable,
    IReadOnlyList<CapabilityScope> Reaches,
    IReadOnlyList<AccessPolicyCellDto> Cells);

/// <summary>What the kurin lets its people under 18 share. A kurin that never set it lets them share nothing.</summary>
public sealed record KurinCardSharingDto(
    bool MinorsMayShare,
    [property: JsonConverter(typeof(JsonNumberEnumConverter<CardField>))] CardField MinorFields,
    bool MinorsMayLink);

/// <summary>A kurin as its pages and the administrators' list see it.</summary>
/// <param name="KurinKey">The kurin.</param>
/// <param name="Number">The kurin's number; null for a підготовчий курінь.</param>
/// <param name="Branch">Яка гілка. Read by the UI, which shows юнацькі речі only where they mean something.</param>
/// <param name="Branches">Every гілка with the kurin's number there, main one first: «5-й курінь УСП · 20-й курінь УПС».</param>
/// <param name="KraiCode">The край it works under.</param>
/// <param name="Stanytsia">Its станиця, as the kurin wrote it.</param>
/// <param name="RegionOrCountry">Its region or country, as the kurin wrote it.</param>
/// <param name="NamedAfter">Whom the kurin is named after.</param>
/// <param name="Description">The kurin's own words about itself.</param>
/// <param name="CurrentUserCount">How many people belong to it now, with an account or without.</param>
/// <param name="ProfileVerificationEnabled">Whether its people's profiles are checked by the провід.</param>
/// <param name="ScoreEnabled">Whether the kurin keeps точкування now; the UI shows its menu, tiles and pages only then.</param>
/// <param name="RoleNames">The kurin's own names for its roles, by role: «Pysar» → «Скриптор». Empty keeps the usual names.</param>
/// <param name="EmblemUrl">A senior kurin's emblem, as a link that expires; null when it has none or is УПЮ.</param>
/// <param name="CanRenameRoles">Whether the kurin may rename its roles at all: senior kurins for now.</param>
public sealed record KurinDto(
    Guid KurinKey,
    int? Number,
    Ulad Branch,
    IReadOnlyList<KurinNumberingDto> Branches,
    string KraiCode,
    string? Stanytsia,
    string? RegionOrCountry,
    string? NamedAfter,
    string? Description,
    int CurrentUserCount,
    bool ProfileVerificationEnabled,
    bool ScoreEnabled,
    IReadOnlyDictionary<string, string> RoleNames,
    string? EmblemUrl,
    bool CanRenameRoles)
{
    /// <summary>A підготовчий курінь has no number yet.</summary>
    public bool IsPreparatory => Number is null;
}

/// <summary>The kurin a row belongs to — shown only when the person stands in more than one.</summary>
public sealed record MyKurinRefDto
{
    public required Guid KurinKey { get; init; }
    public required int? KurinNumber { get; init; }
    /// <summary>Every гілка with the kurin's number there, main one first.</summary>
    public required IReadOnlyList<KurinNumberingDto> Branches { get; init; }
    public required string? NamedAfter { get; init; }
    /// <summary>Whether this is the kurin the token acts in; what can be done from the dashboard depends on it.</summary>
    public required bool IsCurrent { get; init; }

    /// <summary>The kurin of <paramref name="membership"/>, marked current when the token acts in it.</summary>
    public static MyKurinRefDto Of(MembershipDto membership, Guid? currentKurinKey) => new()
    {
        KurinKey = membership.KurinKey,
        KurinNumber = membership.KurinNumber,
        Branches = [.. KurinUladSetRules.Ordered(membership.Numbering, n => n.Branch)],
        NamedAfter = membership.KurinNamedAfter,
        IsCurrent = membership.KurinKey == currentKurinKey
    };
}

/// <summary>Body of <c>POST api/kurin</c>.</summary>
public sealed class CreateKurinRequest
{
    public int Number { get; set; }
    public string? KraiCode { get; set; }
}

/// <summary>
/// Body of <c>PUT api/kurin/{kurinKey}/access-policy</c>: the whole effective matrix, capability →
/// audience → reach, all by name. Kept as strings so a name the server does not know is answered
/// with <c>AccessPolicyInvalid</c> rather than a binding error.
/// </summary>
public sealed class SetKurinAccessPolicyRequest
{
    public Dictionary<string, Dictionary<string, string?>?>? Grants { get; set; }
}

/// <summary>Body of <c>PUT api/kurin/{kurinKey}/card-fields</c>: the optional fields the kurin hides.</summary>
public sealed class SetKurinCardFieldsRequest
{
    public List<string>? Hidden { get; set; }
}

/// <summary>Body of <c>PUT api/kurin/{kurinKey}/card-sharing</c>.</summary>
public sealed class SetKurinCardSharingRequest
{
    public bool MinorsMayShare { get; set; }
    public CardField MinorFields { get; set; }
    public bool MinorsMayLink { get; set; }
}

/// <summary>Body of <c>PUT api/kurin/{kurinKey}/krai</c>.</summary>
public sealed class SetKurinKraiRequest
{
    public string KraiCode { get; set; } = string.Empty;
}

public class UpdateKurinRequest
{
    /// <summary>The kurin's number; null makes it a підготовчий курінь.</summary>
    public int? Number { get; set; }

    /// <summary>Точкування on or off; left out, the kurin keeps what it has.</summary>
    public bool? ScoreEnabled { get; set; }

    /// <summary>The kurin's own role names by role («Pysar» → «Скриптор»); left out, they stay as they are.</summary>
    public Dictionary<string, string?>? RoleNames { get; set; }

    [MaxLength(120)]
    public string? Stanytsia { get; set; }

    [MaxLength(120)]
    public string? RegionOrCountry { get; set; }

    [MaxLength(200)]
    public string? NamedAfter { get; set; }

    [MaxLength(4000)]
    public string? Description { get; set; }

    public bool ProfileVerificationEnabled { get; set; }
}
