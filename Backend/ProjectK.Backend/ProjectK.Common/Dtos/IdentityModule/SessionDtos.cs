using System.Text.Json.Serialization;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.Common.Dtos.IdentityModule;

/// <summary>
/// What the dev role switcher gets: a sign-in as the chosen account, plus the ticket that brings
/// the administrator back without a password.
/// </summary>
public sealed record DevImpersonationDto(LoginUserDto Login, string ReturnTicket, string Role, Guid KurinKey);

public class JwtResponseDto
{
    public string AccessToken { get; set; } = null!;
    public RefreshTokenDto RefreshToken { get; set; } = null!;
}

/// <summary>The access token the load test runs under.</summary>
public sealed record LoadTestSessionDto(string AccessToken);

/// <summary>
/// A sign-in: who signed in, what they may do in the kurin they are in, and the tokens. Every way of
/// getting a session answers with it — the password step, the second factor, activation, a kurin
/// switch, a saved-account switch, the demo seats and the dev role switcher.
/// </summary>
public sealed record LoginUserDto
{
    public required Guid UserKey { get; init; }
    public required Guid? MemberKey { get; init; }

    /// <summary>Whether the person behind the account is a пластунка, so her own role tag reads in the feminine form.</summary>
    public bool IsPlastunka { get; init; }
    public required string Email { get; init; }
    public required bool IsAdmin { get; init; }
    public required IReadOnlyCollection<string> Permissions { get; init; }
    public required IReadOnlyCollection<string> Roles { get; init; }
    public required string? KurinKey { get; init; }
    public required bool RequiresMfa { get; init; }

    /// <summary>
    /// Proof that the password step passed, handed back only when <see cref="RequiresMfa"/> is
    /// set. The second-factor step has to bring it back; without it a code alone is refused.
    /// </summary>
    public string? MfaToken { get; init; }

    public required JwtResponseDto? Tokens { get; init; }

    /// <summary>
    /// Issued when the second factor just passed. The controller turns it into an HttpOnly cookie
    /// and it never reaches the JSON body: a script must not be able to read what makes a device trusted.
    /// </summary>
    [JsonIgnore]
    public MfaTrustGrantModel? MfaTrust { get; init; }
}

public class RefreshTokenDto
{
    public string Token { get; set; } = null!;
    public DateTime Expires { get; set; }
    public bool IsExpired => DateTime.UtcNow >= Expires;
    public DateTime Created { get; set; }
    public string? CreatedByIp { get; set; }
    public DateTime? Revoked { get; set; }
    public string? RevokedByIp { get; set; }
    public string? ReplacedByToken { get; set; }
    public bool IsActive => Revoked == null && !IsExpired;
}

/// <summary>
/// A rotated session and what it may do now. <see cref="Access"/> is additive: a client that
/// reads only the tokens keeps working, one that reads it picks up a change without signing in again.
/// </summary>
public sealed class RefreshTokenResponseDto : JwtResponseDto
{
    public AccessSnapshotDto Access { get; set; } = new();
}

/// <summary>
/// An account this browser is also signed in to, as the account switcher lists it: enough to tell
/// the accounts apart and to colour the role the same way the sidebar does.
/// </summary>
public class SavedAccountDto
{
    public Guid UserKey { get; set; }
    public Guid? MemberKey { get; set; }
    public string Email { get; set; } = string.Empty;

    /// <summary>Empty for an account that has no member yet, such as a bare administrator.</summary>
    public string FullName { get; set; } = string.Empty;

    public string? ProfilePhotoUrl { get; set; }

    /// <summary>Whether the person behind the account is a пластунка, for her role tag.</summary>
    public bool IsPlastunka { get; set; }
    public bool IsAdmin { get; set; }

    /// <summary>System-role names for the kurin the account was last in, for display only.</summary>
    public IReadOnlyCollection<string> Roles { get; set; } = [];
}

/// <summary>Body of <c>POST api/demo/login</c>: the seat to take in the demo kurin.</summary>
public sealed record EnterDemoRequest([property: JsonRequired] DemoSeat Seat);

/// <summary>Body of <c>POST api/dev/impersonate/member</c>: the person to sign in as.</summary>
public record ImpersonateMemberRequest([property: JsonRequired] Guid MemberKey);

/// <summary>Body of <c>POST api/dev/impersonate</c>: the role to hold, in this kurin or the current one.</summary>
public record ImpersonateRoleRequest([property: JsonRequired] DevRole Role, Guid? KurinKey);

/// <summary>Body of <c>POST api/auth/loadtest-login</c>.</summary>
public sealed class LoadTestLoginRequest
{
    public string ApiKey { get; set; } = string.Empty;
}

public class LoginUserRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>Body of <c>POST api/dev/return</c>: the ticket an impersonation handed out.</summary>
public record ReturnFromImpersonationRequest(string Ticket);

/// <summary>Body of <c>POST api/auth/accounts/switch</c>: the kept account to make the one in use.</summary>
public sealed class SwitchAccountRequest
{
    [JsonRequired]
    public Guid UserKey { get; set; }
}
