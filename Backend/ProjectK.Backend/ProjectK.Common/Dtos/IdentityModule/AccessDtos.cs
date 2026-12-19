using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Dtos.IdentityModule;

/// <summary>
/// What an account may do in the kurin it is in, as the clients read it: the same four facts the
/// sign-in response carries, so a refresh can hand a changed office or policy to a session that
/// is already open.
/// </summary>
public sealed class AccessSnapshotDto
{
    public bool IsAdmin { get; init; }
    public IReadOnlyCollection<string> Roles { get; init; } = [];

    /// <summary>Permission claim values (<c>Resource:Action:Scope</c>), resolved with the kurin's policy.</summary>
    public IReadOnlyCollection<string> Permissions { get; init; } = [];

    public string? KurinKey { get; init; }
}

/// <summary>A kurin this account may stand in.</summary>
/// <param name="Kind">Юнацьке членство чи виховний склад — the same person may be either, in different kurins.</param>
/// <param name="Branches">Every гілка with the kurin's number there, main one first.</param>
public sealed record KurinScopeOptionDto(
    Guid KurinKey,
    int? KurinNumber,
    Ulad Branch,
    string? NamedAfter,
    MembershipKind Kind,
    IReadOnlyList<KurinNumberingDto> Branches);

public class CheckEntityAccessRequest
{
    public string EntityType { get; set; } = string.Empty;
    public string EntityKey { get; set; } = string.Empty;
    public string? Action { get; set; }

    // Kept for backward compatibility with existing clients.
    // Backend ignores this value for security decisions and uses claims/context scope only.
    public string? ActiveKurinKey { get; set; }
}

/// <summary>Body of <c>POST api/auth/kurin-scope</c>: the kurin to act in, or none.</summary>
public sealed class SetKurinScopeRequest
{
    public Guid? KurinKey { get; set; }
}

/// <summary>Body of <c>PUT api/settings/{key}</c>.</summary>
public record UpdateSettingRequest(string Value);
