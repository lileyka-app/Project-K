using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Entities.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Options.ProbesAndBadgesModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Infrastructure.BackgroundServices;
using ProjectK.Infrastructure.Integrations.Catalog;

namespace ProjectK.Infrastructure.Persistence.Seeding;

/// <summary>
/// Brings a tier to its starting point: the system roles everywhere, and on the tiers that seed demo data
/// the well-known accounts, kurin 1 rebuilt from scratch and the E2E fixtures. Resolved from a fresh scope
/// for each run, so one seeding never shares a unit of work with whatever started it.
/// </summary>
public sealed partial class DataSeeder(IServiceProvider services)
{
    /// <summary>
    /// The address of the administrator this file creates for the tiers that seed demo data. It is
    /// the only administrator whose password lives in the repository, so everything below tells it
    /// apart from an administrator the instance was configured with.
    /// </summary>
    private const string SeededAdministratorEmail = "admin@projectk.com";

    public async Task SeedAsync()
    {
        var roleManager = services.GetRequiredService<RoleManager<AppRole>>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        var dbContext = services.GetRequiredService<AppDbContext>();
        var env = services.GetRequiredService<IHostEnvironment>();

        // 1. Seed the two roles the identity store still holds. Office roles are not among them:
        // what an office grants is worked out from the registry for the kurin the account is in,
        // and storing it on the account is what used to make it true everywhere at once.
        foreach (var roleName in new[] { SystemRoleRules.Admin, SystemRoleRules.Member })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new AppRole(roleName));
            }
        }

        // 2. Demo accounts exist only where demo data does, and demo data exists only on the two
        // tiers that are meant to start from the same point every time: Development and E2E.
        // The well-known administrator used to be created in production too, with the password
        // that sits in this file; a deployed instance now gets its first administrator through the
        // setup wizard instead, and this repository holds no password that opens one.
        //
        // Staging and Tailscale used to be on the demo list as well, and it cost real data: the
        // reset below wipes kurin 1 outright, so whatever people entered on a stand shown to
        // them was gone at the next `dev.sh up`, and every account that stood in that kurin was
        // left pointing at a key that no longer existed (STAB-07, STAB-05). Those tiers now keep
        // what they have and get their first administrator the way production does.
        // Demo is the public stand: it seeds like Development and is put back to this state every
        // night by DemoResetBackgroundService.
        var seedsDemoData = env.IsDevelopment() || env.EnvironmentName == "E2E" || env.EnvironmentName == "Demo";
        if (!seedsDemoData)
        {
            await WarnWhenNoAdministratorAsync(services, userManager);
            return;
        }

        await EnsureSeededAdministratorAsync(services, userManager);

        // 3. The load-test account: passwordless, reachable only through LoadTestLoginKey.
        await EnsurePasswordlessUser(userManager, "loadtest@projectk.com", "Load", "Tester", UserRole.Member);

        await ResetKurin1DataAsync(dbContext, userManager);

        // 4. Seed comprehensive demo data (kurin, groups, mentors, members). The catalogue service
        // starts after this, so without the built-in copy nobody would get a probe or a вмілість.
        var catalog = services.GetRequiredService<CatalogService>();
        if (!catalog.IsLoaded)
        {
            CatalogSyncBackgroundService.LoadBuiltIn(catalog, services.GetRequiredService<IOptions<CatalogOptions>>().Value.BaseUrl);
        }

        var demoSeeder = services.GetRequiredService<IDemoDataSeeder>();
        await demoSeeder.SeedAsync();

        // Named fixtures the Playwright suite addresses directly. E2E only: they live in their own
        // kurin and must not leak into demo data for other environments.
        if (env.EnvironmentName == "E2E")
        {
            await services.GetRequiredService<E2eFixtureSeeder>().SeedAsync();
        }
    }

    /// <summary>
    /// Creates the well-known administrator for a tier that seeds demo data, unless this instance
    /// already has an administrator of its own.
    /// </summary>
    /// <remarks>
    /// <see cref="EnsureUser"/> recognises an account by its address and nothing else, so moving the
    /// real administrator to a real address left nothing at <see cref="SeededAdministratorEmail"/> —
    /// and the next start quietly created a second administrator there, with the password that sits
    /// in this file. The tier gate above keeps that out of a deployed instance; this keeps it out of
    /// any database that already has an administrator, whichever tier the process believes it is.
    /// </remarks>
    internal static async Task EnsureSeededAdministratorAsync(IServiceProvider services, UserManager<AppUser> userManager)
    {
        if (await HasConfiguredAdministratorAsync(userManager))
        {
            if (services.GetService<ILoggerFactory>()?.CreateLogger(nameof(DataSeeder)) is { } configuredLog)
            {
                LogAnAdministratorIsAlreadyConfigured(configuredLog);
            }
            return;
        }

        await EnsureUser(userManager, SeededAdministratorEmail, "System", "Admin", UserRole.Admin, "Admin@12345");
    }

    /// <summary>
    /// True when the administrator role is held under any address other than the one this file
    /// seeds — an administrator the instance was configured with, rather than one it was born with.
    /// </summary>
    internal static async Task<bool> HasConfiguredAdministratorAsync(UserManager<AppUser> userManager)
    {
        var administrators = await userManager.GetUsersInRoleAsync(SystemRoleRules.Admin);
        return administrators.Any(administrator => !IsSeededAdministrator(administrator));
    }

    private static bool IsSeededAdministrator(AppUser user) =>
        string.Equals(user.Email, SeededAdministratorEmail, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Said out loud at startup, because a deployment with no administrator is one nobody can
    /// manage until somebody opens the setup wizard — and the log is where that is first noticed.
    /// </summary>
    private static async Task WarnWhenNoAdministratorAsync(IServiceProvider services, UserManager<AppUser> userManager)
    {
        var administrators = await userManager.GetUsersInRoleAsync(SystemRoleRules.Admin);
        if (administrators.Count > 0)
        {
            return;
        }

        if (services.GetService<ILoggerFactory>()?.CreateLogger(nameof(DataSeeder)) is { } log)
        {
            LogNoAdministratorAccountExistsYet(log);
        }
    }

    /// <summary>
    /// The kurin the reset wipes: УПЮ kurin 1 of Україна. One moved to another край by hand on a dev
    /// database still holds the seeded accounts, and left alone it made the next run reuse them on
    /// top of the old rows; with no Ukrainian kurin 1, that one is the seeder's. A УСП or УПС kurin 1
    /// is someone else's and never matches: numbers are counted apart in each гілка.
    /// </summary>
    internal static Task<Kurin?> FindSeederKurinAsync(AppDbContext dbContext)
        => dbContext.Kurins
            .Where(k => k.Branch == Ulad.UPYu && k.Number == 1)
            .OrderBy(k => k.KraiCode == Krai.Ukraine ? 0 : 1)
            .FirstOrDefaultAsync();

    [LoggerMessage(Level = LogLevel.Information, Message = "An administrator is already configured; the seeded administrator account is not created.")]
    private static partial void LogAnAdministratorIsAlreadyConfigured(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "No administrator account exists yet; the first visitor is sent to the setup wizard to create one.")]
    private static partial void LogNoAdministratorAccountExistsYet(ILogger logger);
}
