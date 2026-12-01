using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>A гілка and the kurin's number in it, as it is read and shown.</summary>
public sealed record KurinNumberingDto(Ulad Branch, int? Number);

/// <summary>The inclusive range of kurin numbers, as the forms read it.</summary>
public sealed record KurinNumberRangeDto(int Min, int Max);

/// <summary>
/// A kurin's request to change its гілки, as the kurin and the administrator see it.
/// <c>CurrentBranches</c> is what the kurin has now, main гілка first; <c>WantedBranches</c> is what it
/// asks to have instead.
/// </summary>
public sealed record UladChangeDto(
    Guid KurinBranchRequestKey,
    Guid KurinKey,
    string KraiCode,
    string? KurinNamedAfter,
    IReadOnlyList<KurinNumberingDto> CurrentBranches,
    IReadOnlyList<KurinNumberingDto> WantedBranches,
    string? Note,
    UladChangeStatus Status,
    string? RequestedByName,
    DateTime RequestedAtUtc,
    DateTime? ReviewedAtUtc);

/// <summary>Body of <c>POST api/kurin/{kurinKey}/branch-request</c>: a null number leaves that гілка out.</summary>
public sealed class SubmitUladChangeRequest
{
    public int? UspNumber { get; set; }
    public int? UpsNumber { get; set; }
    public string? Note { get; set; }
}
