using System.ComponentModel.DataAnnotations;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>A гурток with the edition of the probe programme it walks and where each youth stands.</summary>
/// <param name="GroupKey">The гурток.</param>
/// <param name="Name">Its name.</param>
/// <param name="Edition">The edition the гурток walks: null for the unnamed one, and also when the
/// one it chose is gone from the catalogue — then its youths are back on the unnamed one.</param>
/// <param name="CanChange">Whether the caller may switch it: the kurin's «Обирати пробу гуртку».</param>
/// <param name="Members">Its youths, each with what decides their edition.</param>
public sealed record GroupProbeEditionDto(
    Guid GroupKey,
    string Name,
    string? Edition,
    bool CanChange,
    IReadOnlyList<GroupMemberStandingDto> Members);

/// <summary>
/// The probe edition of every гурток in a kurin, for the kurin's settings: the editions the
/// catalogue offers its край and, per гурток, where each youth stands.
/// </summary>
public sealed record KurinProbeEditionsDto(
    IReadOnlyList<ProbeEditionDto> Editions,
    IReadOnlyList<GroupProbeEditionDto> Groups);

/// <summary>One edition of the probe programme the catalogue offers.</summary>
/// <param name="Id">The catalogue id of the edition, e.g. "upyu-2026"; null for the unnamed one.</param>
/// <param name="Title">The name the catalogue gives the edition; null for the unnamed one, which the
/// clients call «Звичайна проба» themselves.</param>
/// <param name="IsTrial">The catalogue still marks the edition as in апробація.</param>
/// <param name="ProbeTitles">Its probes in order, so the choice says what it is.</param>
public sealed record ProbeEditionDto(string? Id, string? Title, bool IsTrial, IReadOnlyList<string> ProbeTitles);

public class SetGroupProbeEditionRequest
{
    /// <summary>The catalogue's edition, e.g. "upyu-2026"; null or empty for the unnamed one.</summary>
    [MaxLength(64)]
    public string? Edition { get; set; }
}
