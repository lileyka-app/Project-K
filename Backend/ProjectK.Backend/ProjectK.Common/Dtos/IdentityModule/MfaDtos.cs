namespace ProjectK.Common.Dtos.IdentityModule;

/// <summary>
/// What enabling the second factor answers with. <paramref name="Tokens"/> is the session that
/// replaces the ones just ended: minted after the change, so its <c>amr</c> already says so and the
/// browser carries on without signing in again.
/// </summary>
public record MfaEnableResponseDto(bool Enabled, IEnumerable<string> RecoveryCodes, JwtResponseDto? Tokens = null);

public record MfaRecoveryCodesResponseDto(IEnumerable<string> RecoveryCodes);

public record MfaSetupResponseDto(string SharedKey, string AuthenticatorUri, string QrCodeBase64);

/// <summary>Whether the signed-in account has a second factor, and whether its offices require one.</summary>
public sealed record MfaStatusDto(bool IsMfaEnabled, bool IsMfaRequired);

public record DisableMfaRequest(string CurrentPassword);

/// <summary>
/// The second step of a sign-in. <paramref name="MfaToken"/> is what the password step answered
/// with; without it a code alone is refused.
/// </summary>
public record MfaLoginRequest(string Email, string Code, bool RememberMe, string? MfaToken = null);

public record MfaRecoveryCodesRequest(string CurrentPassword);

public record MfaVerifyRequest(string Code);

public record ResetMfaRequest(string CurrentPassword);
