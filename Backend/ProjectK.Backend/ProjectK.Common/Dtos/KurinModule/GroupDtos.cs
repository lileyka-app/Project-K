using System.ComponentModel.DataAnnotations;

namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>A гурток as the kurin's pages see it.</summary>
/// <param name="GroupKey">The гурток.</param>
/// <param name="KurinKey">The kurin it is in.</param>
/// <param name="Name">Its name.</param>
/// <param name="Description">The гурток's own words about itself.</param>
/// <param name="SilhouetteUrl">The гурток's silhouette, as a link that expires; null when it has none.</param>
/// <param name="KurinNumber">The number of the kurin it is in; null when that kurin is підготовчий or was not read.</param>
public sealed record GroupDto(
    Guid GroupKey,
    Guid KurinKey,
    string Name,
    string? Description,
    string? SilhouetteUrl,
    int? KurinNumber);

/// <summary>A гурток as a link names it: enough to show it and to open it.</summary>
public sealed record GroupRefDto(Guid GroupKey, string Name);

/// <summary>A гурток the person belongs to as a youth, or leads, in one of their kurins.</summary>
public sealed record MyGroupDto
{
    public required Guid GroupKey { get; init; }
    public required MyKurinRefDto Kurin { get; init; }
    public required string Name { get; init; }
    public required string? SilhouetteUrl { get; init; }
    /// <summary>The person stands in it as a youth.</summary>
    public required bool IsOwn { get; init; }
    /// <summary>The person leads it — an office in its провід, or a mentor assignment.</summary>
    public required bool IsLed { get; init; }
}

public class CreateGroupRequest
{
    public string Name { get; set; } = string.Empty;
    public Guid KurinKey { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }
}

public class UpdateGroupRequest
{
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }
}
