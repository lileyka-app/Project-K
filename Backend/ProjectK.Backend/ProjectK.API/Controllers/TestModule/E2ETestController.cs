using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProjectK.API.Hosting;
using ProjectK.Common.Rules.Shared;
using ProjectK.Infrastructure.Persistence;
using ProjectK.Infrastructure.Persistence.Seeding;

namespace ProjectK.API.Controllers.TestModule;

/// <summary>
/// Fixtures for the end-to-end suite. Outside the E2E environment the controller is taken out of the
/// application model by <see cref="E2EOnlyControllerFeatureProvider"/>, so its routes do not exist
/// in a normal deployment; the environment check inside each action is the second line, for a host
/// that was built without that provider.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/test/e2e")]
public sealed partial class E2ETestController(
    IWebHostEnvironment environment,
    IConfiguration configuration,
    IServiceProvider services,
    AppDbContext dbContext,
    ILogger<E2ETestController> logger)
    : ControllerBase
{
    private const string ResetTokenHeader = "X-E2E-Reset-Token";

    /// <summary>Returns the database to the seeded fixture state.</summary>
    /// <remarks>
    /// The suite calls this between runs. Without it the run inherits whatever the previous one left behind
    /// — accumulated accounts eventually hit the beta cap and the suite starts failing in ways that look
    /// like flakes.
    /// </remarks>
    [AllowAnonymous]
    [HttpPost("reset")]
    public async Task<IActionResult> Reset(
        [FromHeader(Name = ResetTokenHeader)] string? resetToken, CancellationToken cancellationToken)
    {
        var guard = ValidateE2ERequest(resetToken);
        if (guard != null)
        {
            return guard;
        }

        await dbContext.Database.EnsureDeletedAsync(cancellationToken);
        await dbContext.Database.MigrateAsync(cancellationToken);
        using (var seeding = services.CreateScope())
        {
            await seeding.ServiceProvider.GetRequiredService<DataSeeder>().SeedAsync();
        }

        return Ok(new
        {
            status = "reset",
            environment = environment.EnvironmentName,
            users = new
            {
                admin = "admin@projectk.com",
                manager = "manager1@projectk.com",
                mentor = "mentor1@projectk.com",
                member = "g1member1@projectk.com"
            }
        });
    }

    /// <summary>Returns the newest invitation token for an address, standing in for reading the email.</summary>
    [AllowAnonymous]
    [HttpGet("invitations/by-email")]
    public async Task<IActionResult> GetLatestInvitationByEmail(
        [FromQuery] string email, [FromHeader(Name = ResetTokenHeader)] string? resetToken, CancellationToken cancellationToken)
    {
        var guard = ValidateE2ERequest(resetToken);
        if (guard != null)
        {
            return guard;
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return this.Failure(ResultType.BadRequest, "EmailRequired", "Email is required.");
        }

        var trimmedEmail = email.Trim();
        var normalizedEmail = trimmedEmail.ToUpperInvariant();
        var invitation = await dbContext.AccountInvitations
            .AsNoTracking()
            .Include(item => item.WaitlistEntry)
            .Include(item => item.TargetUser)
            .Where(item =>
                item.WaitlistEntry.Email == trimmedEmail ||
                (item.TargetUser != null && item.TargetUser.NormalizedEmail == normalizedEmail))
            .OrderByDescending(item => item.WaitlistEntry.InvitationSentAtUtc)
            .ThenByDescending(item => item.ExpiresAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (invitation == null)
        {
            return this.Failure(ResultType.NotFound, "InvitationNotFound", "Invitation was not found.");
        }

        return Ok(new
        {
            invitation.AccountInvitationKey,
            invitation.Token,
            invitation.WaitlistEntryKey,
            invitation.TargetUserKey,
            invitation.ExpiresAtUtc,
            invitation.UsedAtUtc,
            invitation.IsRevoked,
            Email = invitation.WaitlistEntry.Email
        });
    }

    private IActionResult? ValidateE2ERequest(string? providedToken)
    {
        if (!environment.IsEnvironment("E2E"))
        {
            // Deliberately bare: a structured error would confirm the endpoint exists outside E2E.
            return NotFound();
        }

        var expectedToken = configuration["E2E:ResetToken"];
        if (string.IsNullOrWhiteSpace(expectedToken))
        {
            LogE2EEndpointRequestedButE2E(logger);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "E2E reset is not configured." });
        }

        if (providedToken is null || !SecretRules.Matches(providedToken, expectedToken))
        {
            return this.Failure(ResultType.Unauthorized, "InvalidResetToken", "Invalid E2E reset token.");
        }

        return null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "E2E endpoint requested, but E2E:ResetToken is not configured.")]
    private static partial void LogE2EEndpointRequestedButE2E(ILogger logger);
}
