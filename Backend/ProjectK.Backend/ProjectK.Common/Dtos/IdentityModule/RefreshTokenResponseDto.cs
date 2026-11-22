namespace ProjectK.Common.Dtos.IdentityModule;

/// <summary>
/// A rotated session and what it may do now. <see cref="Access"/> is additive: a client that
/// reads only the tokens keeps working, one that reads it picks up a change without signing in again.
/// </summary>
public sealed class RefreshTokenResponseDto : JwtResponseDto
{
    public AccessSnapshotDto Access { get; set; } = new();
}
