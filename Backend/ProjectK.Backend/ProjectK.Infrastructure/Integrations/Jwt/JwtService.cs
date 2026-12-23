using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.Infrastructure.Integrations.Jwt;

public class JwtService(IConfiguration config, TimeProvider timeProvider) : IJwtService
{
    private const string PurposeClaim = "purpose";
    private const string MfaChallengePurpose = "mfa-challenge";
    private static readonly TimeSpan MfaChallengeLifetime = TimeSpan.FromMinutes(5);

    // The dev role switcher's way back to the administrator: long enough for a testing session,
    // short enough that a ticket left in a browser is not a standing door.
    private const string DevReturnPurpose = "dev-return";
    private static readonly TimeSpan DevReturnLifetime = TimeSpan.FromHours(12);

    private const string MfaTrustPurpose = "mfa-trust";
    private const string SecurityStampClaim = "stamp";
    private const int DefaultMfaTrustDays = 7;

    private const string ArchiveDangerPurpose = "archive-danger";
    private const string KurinClaim = "kurin";
    private const string TicketClaim = "ticket";

    /// <summary>Генерує JWT access token</summary>
    public string GenerateAccessToken(string userId, string email, IEnumerable<string> roles, string? kurinKey, bool hasSecondFactor)
    {
        var now = timeProvider.GetUtcNow();
        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(AccessTokenClaimRules.AuthenticationMethods, hasSecondFactor ? AccessTokenClaimRules.Mfa : AccessTokenClaimRules.Password),
            new Claim(AccessTokenClaimRules.IssuedAt, now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        if (kurinKey != null)
        {
            claims.Add(new Claim(AccessTokenClaimRules.KurinKey, kurinKey));
        }

        var creds = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: claims,
            expires: now.UtcDateTime.AddMinutes(int.Parse(config["Jwt:ExpiresInMinutes"] ?? throw new InvalidOperationException("Jwt:ExpiresInMinutes is not set."), CultureInfo.InvariantCulture)),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>Генерує refresh token</summary>
    public RefreshTokenDto GenerateRefreshToken()
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);

        return new RefreshTokenDto
        {
            Token = Convert.ToBase64String(randomBytes),
            Expires = timeProvider.GetUtcNow().UtcDateTime.AddDays(int.Parse(config["Jwt:RefreshTokenExpiresInDays"] ?? throw new InvalidOperationException("Jwt:RefreshTokenExpiresInDays is not set."), CultureInfo.InvariantCulture)),
            Created = DateTime.UtcNow
        };
    }

    /// <inheritdoc />
    public string GenerateMfaChallengeToken(Guid userId) => GeneratePurposeToken(userId, MfaChallengePurpose, MfaChallengeLifetime);

    /// <inheritdoc />
    public Guid? ReadMfaChallenge(string token) => ReadPurposeToken(token, MfaChallengePurpose);

    /// <inheritdoc />
    public string GenerateDevReturnTicket(Guid userId) => GeneratePurposeToken(userId, DevReturnPurpose, DevReturnLifetime);

    /// <inheritdoc />
    public Guid? ReadDevReturnTicket(string token) => ReadPurposeToken(token, DevReturnPurpose);

    public string GenerateArchiveDangerTicket(Guid userId, Guid kurinKey, Guid ticketId, string securityStamp, DateTime expiresUtc) =>
        GeneratePurposeToken(
            userId,
            ArchiveDangerPurpose,
            expiresUtc - timeProvider.GetUtcNow().UtcDateTime,
            [
                new Claim(KurinClaim, kurinKey.ToString()),
                new Claim(TicketClaim, ticketId.ToString()),
                new Claim(SecurityStampClaim, securityStamp)
            ]);

    public ArchiveDangerTicketModel? ReadArchiveDangerTicket(string token)
    {
        var principal = ReadPurposePrincipal(token, ArchiveDangerPurpose);
        if (principal is null
            || !Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
            || !Guid.TryParse(principal.FindFirst(KurinClaim)?.Value, out var kurinKey)
            || !Guid.TryParse(principal.FindFirst(TicketClaim)?.Value, out var ticketId)
            || principal.FindFirst(SecurityStampClaim)?.Value is not { } stamp)
        {
            return null;
        }

        return new ArchiveDangerTicketModel(userId, kurinKey, ticketId, stamp);
    }

    public MfaTrustGrantModel GenerateMfaTrustToken(Guid userId, string securityStamp)
    {
        var days = int.TryParse(config["Security:MfaTrustDays"], out var configured) && configured > 0
            ? configured
            : DefaultMfaTrustDays;
        var lifetime = TimeSpan.FromDays(days);
        var token = GeneratePurposeToken(userId, MfaTrustPurpose, lifetime, [new Claim(SecurityStampClaim, securityStamp)]);
        return new MfaTrustGrantModel(token, timeProvider.GetUtcNow().UtcDateTime.Add(lifetime));
    }

    public MfaTrustModel? ReadMfaTrust(string token)
    {
        var principal = ReadPurposePrincipal(token, MfaTrustPurpose);
        if (principal is null || !Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
        {
            return null;
        }

        var stamp = principal.FindFirst(SecurityStampClaim)?.Value;
        return stamp is null ? null : new MfaTrustModel(userId, stamp);
    }

    /// <summary>
    /// A short-lived token that proves one thing about one account and nothing else. Its own
    /// audience, so the bearer middleware never accepts it as an access token: the two are
    /// signed with the same key and would otherwise look alike.
    /// </summary>
    private string GeneratePurposeToken(Guid userId, string purpose, TimeSpan lifetime, IEnumerable<Claim>? extraClaims = null)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(PurposeClaim, purpose)
        };
        if (extraClaims is not null)
        {
            claims.AddRange(extraClaims);
        }

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: PurposeAudience(purpose),
            claims: claims,
            expires: timeProvider.GetUtcNow().UtcDateTime.Add(lifetime),
            signingCredentials: new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private Guid? ReadPurposeToken(string token, string purpose)
    {
        var principal = ReadPurposePrincipal(token, purpose);
        return principal is not null && Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId)
            ? userId
            : null;
    }

    private ClaimsPrincipal? ReadPurposePrincipal(string token, string purpose)
    {
        // Claims are read as written: the default handler renames "sub" to NameIdentifier on the
        // way in, which is a surprise nobody needs here.
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };

        try
        {
            var principal = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = config["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = PurposeAudience(purpose),
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = SigningKey,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            }, out _);

            return principal.FindFirst(PurposeClaim)?.Value == purpose ? principal : null;
        }
        catch (SecurityTokenException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private SymmetricSecurityKey SigningKey => new(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));

    private string PurposeAudience(string purpose) => $"{config["Jwt:Audience"]}:{purpose}";
}
