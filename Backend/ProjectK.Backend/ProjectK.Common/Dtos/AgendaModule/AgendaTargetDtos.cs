using System.Text.Json.Serialization;
using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Common.Dtos.AgendaModule;

public sealed record AgendaAssignmentDto
{
    public required Guid AgendaAssignmentKey { get; set; }
    public required AgendaTargetType TargetType { get; set; }
    public required Guid TargetKey { get; set; }

    /// <summary>Human label for the target (kurin number, group name, member full name).</summary>
    public required string? Label { get; set; }

    public required AgendaCompletionMode CompletionMode { get; set; }

    /// <summary>The target's state; in «кожному окремо» what its people's parts add up to now.</summary>
    public required AgendaItemStatus Status { get; set; }

    /// <summary>Who last moved it and when — never a «done» without a name.</summary>
    public required string? StatusChangedByName { get; set; }
    public required DateTime? StatusChangedAtUtc { get; set; }

    /// <summary>Whether this viewer may move the target's single state (never in «кожному окремо»).</summary>
    public required bool CanChangeStatus { get; set; }

    /// <summary>«Кожному окремо» only: how many of the people in the target are done, of how many.</summary>
    public required int? DoneCount { get; set; }
    public required int? PeopleCount { get; set; }

    /// <summary>
    /// «Кожному окремо», for those who run the target: everyone in it with their part. Others see the
    /// counts and their own part, not the list — a youth has no need of who else has not paid.
    /// </summary>
    public required List<AgendaPartDto>? Parts { get; set; }
}

/// <summary>
/// The "Assign for" tree, flagged by what the kurin's policy lets the current user target: each kind of
/// target (the kurin, a гурток, a провід, a person, a tag) has its own row. A гурток is listed when anything
/// in it may be picked.
/// </summary>
public sealed record AgendaAssignTargetsDto
{
    public required bool CanTargetKurin { get; set; }
    public required Guid KurinKey { get; set; }
    public required string KurinLabel { get; set; }

    /// <summary>Kurin-level проводи the viewer may target: КВ and Курінний провід.</summary>
    public required List<AgendaLeadershipTargetDto> KurinLeaderships { get; set; }
    public required List<AgendaGroupTargetDto> Groups { get; set; }

    /// <summary>
    /// People in no гурток and not in the КВ — in a senior kurin, everyone. Listed one by one, so an
    /// item can be aimed at a person a гурток would never reach.
    /// </summary>
    public required List<AgendaMemberTargetDto> UnplacedMembers { get; set; }

    /// <summary>The kurin's tags, when it uses them and the viewer may aim at them; empty otherwise.</summary>
    public required List<AgendaTagTargetDto> Tags { get; set; }
}

public sealed record AgendaGroupTargetDto
{
    public required Guid GroupKey { get; set; }
    public required string Name { get; set; }

    /// <summary>False when the group is shown only as a container for its members (no group-level target right).</summary>
    public required bool CanTargetGroup { get; set; }

    /// <summary>The group's Гуртковий провід, when it has an active office; null otherwise.</summary>
    public required AgendaLeadershipTargetDto? Leadership { get; set; }
    public required List<AgendaMemberTargetDto> Members { get; set; }
}

public sealed record AgendaLeadershipTargetDto
{
    public required Guid LeadershipKey { get; set; }
    public required string Label { get; set; }
    public required bool CanTarget { get; set; }

    /// <summary>
    /// The КВ's members who are in no гурток, to pick one by one; a member placed in a гурток is
    /// picked there. Empty for every other провід.
    /// </summary>
    public required List<AgendaMemberTargetDto> Members { get; set; }
}

public sealed record AgendaMemberTargetDto
{
    public required Guid MemberKey { get; set; }
    public required string FullName { get; set; }

    /// <summary>False when the person is listed only beside the гурток or провід the viewer may pick.</summary>
    public required bool CanTarget { get; set; }
}

/// <summary>One person's part of a target done «кожному окремо».</summary>
public sealed record AgendaPartDto
{
    public required Guid MemberKey { get; set; }
    public required string Name { get; set; }
    public required AgendaItemStatus Status { get; set; }
    public required string? ChangedByName { get; set; }
    public required DateTime? ChangedAtUtc { get; set; }
    public required bool CanChangeStatus { get; set; }
}

/// <summary>Everyone carrying a kurin tag, as one target.</summary>
public sealed record AgendaTagTargetDto
{
    public required Guid KurinTagKey { get; set; }
    public required string Name { get; set; }
    public required string ColorHex { get; set; }
}

/// <summary>
/// One selected "Assign for" target. TargetKey is a KurinKey, GroupKey or MemberKey per TargetType.
/// </summary>
public sealed class AgendaTargetRequest
{
    public AgendaTargetType TargetType { get; set; }
    public Guid TargetKey { get; set; }

    /// <summary>
    /// Ignored for a member target, which is always one person's. Left out, a new target is
    /// <see cref="AgendaCompletionMode.Shared"/> and a kept one keeps what it has — so a client that
    /// re-states targets without modes (a drag on the calendar) never reshapes them.
    /// </summary>
    public AgendaCompletionMode? CompletionMode { get; set; }
}

/// <summary>Body for moving one target; <c>MemberKey</c> names whose part, in «кожному окремо».</summary>
public sealed record ChangeAgendaTargetStatusRequest([property: JsonRequired] AgendaItemStatus Status, Guid? MemberKey);
