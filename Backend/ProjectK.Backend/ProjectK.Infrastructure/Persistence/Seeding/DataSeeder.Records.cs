using System.Diagnostics.CodeAnalysis;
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
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Options.ProbesAndBadgesModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Infrastructure.BackgroundServices;
using ProjectK.Infrastructure.Integrations.Catalog;

namespace ProjectK.Infrastructure.Persistence.Seeding;

/// <summary>The records the seeders build on: accounts, гуртки, members and their offices, each made once and found again on the next run.</summary>
public sealed partial class DataSeeder
{
    private static async Task<AppUser?> EnsurePasswordlessUser(UserManager<AppUser> userManager, string email, string firstName, string lastName, UserRole role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                OnboardingStatus = OnboardingStatus.Active
            };

            // Create user without a password
            var result = await userManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to create the account {email} (activation pending): {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }

            await userManager.AddToRoleAsync(user, role.ToClaimValue());
        }
        return user;
    }

    /// <summary>
    /// The password every seeded demo/fixture account gets. Seeded accounts exist only in
    /// non-production environments.
    /// </summary>
    [SuppressMessage("Security", "S2068:Hard-coded passwords are security-sensitive",
        Justification = "The shared password of demo and fixture accounts, which exist only outside production.")]
    internal const string SeededPassword = "User@12345";

    /// <summary>Finds the named group in the kurin, creating it when it is missing.</summary>
    internal static async Task<Group> EnsureGroupAsync(
        AppDbContext dbContext,
        string name,
        Guid kurinKey,
        CancellationToken cancellationToken = default)
    {
        var group = await dbContext.Groups
            .FirstOrDefaultAsync(g => g.Name == name && g.KurinKey == kurinKey, cancellationToken);
        if (group == null)
        {
            group = new Group(name, kurinKey);
            dbContext.Groups.Add(group);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return group;
    }

    /// <summary>
    /// Everything a seeder says about one person. The optional part is what tells a юнак from the
    /// виховник who runs their гурток: the kind of membership, when it began, and the details a
    /// картка shows that fixtures never needed.
    /// </summary>
    internal sealed record SeededMember(
        string Email,
        string FirstName,
        string? MiddleName,
        string LastName,
        Guid KurinKey,
        Guid? GroupKey,
        string PhoneNumber,
        DateOnly DateOfBirth,
        MembershipKind Kind = MembershipKind.Youth,
        DateTime? JoinedAtUtc = null,
        string? Address = null,
        string? School = null);

    /// <summary>
    /// Finds the member by email, creating the member row and its linked account when missing.
    /// Keyed on email so re-running a seeder does not give one account a second member row.
    /// </summary>
    internal static Task<Member> EnsureMemberAsync(
        AppDbContext dbContext,
        UserManager<AppUser> userManager,
        string email,
        string firstName,
        string lastName,
        Guid kurinKey,
        Guid? groupKey,
        string phoneNumber,
        DateOnly dateOfBirth,
        CancellationToken cancellationToken = default)
    {
        return EnsureMemberAsync(
            dbContext,
            userManager,
            new SeededMember(email, firstName, null, lastName, kurinKey, groupKey, phoneNumber, dateOfBirth),
            cancellationToken);
    }

    internal static async Task<Member> EnsureMemberAsync(
        AppDbContext dbContext,
        UserManager<AppUser> userManager,
        SeededMember person,
        CancellationToken cancellationToken = default)
    {
        var user = await EnsureUser(userManager, person.Email, person.FirstName, person.LastName, UserRole.Member, SeededPassword);

        // The account settings page reads the phone from the account, not the card.
        if (!string.Equals(user!.PhoneNumber, person.PhoneNumber, StringComparison.Ordinal))
        {
            user.PhoneNumber = person.PhoneNumber;
            await userManager.UpdateAsync(user);
        }

        var member = await dbContext.Members.FirstOrDefaultAsync(m => m.Email == person.Email, cancellationToken);
        if (member == null)
        {
            member = new Member
            {
                FirstName = person.FirstName,
                MiddleName = person.MiddleName,
                LastName = person.LastName,
                Email = person.Email,
                PhoneNumber = person.PhoneNumber,
                DateOfBirth = person.DateOfBirth,
                Address = person.Address,
                School = person.School,
                UserKey = user.Id
            };
            dbContext.Members.Add(member);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        // Seeded people are written straight to the tables, so nothing announces where they were
        // put. Without this row they exist and belong to no kurin, which is to say they are in
        // no list and in nobody's reach.
        var alreadyPlaced = await dbContext.Memberships.AnyAsync(
            ms => ms.MemberKey == member.MemberKey && ms.LeftAtUtc == null,
            cancellationToken);
        if (!alreadyPlaced)
        {
            dbContext.Memberships.Add(new Membership
            {
                MemberKey = member.MemberKey,
                UserKey = member.UserKey,
                KurinKey = person.KurinKey,
                GroupKey = person.GroupKey,
                Kind = person.Kind,
                JoinedAtUtc = person.JoinedAtUtc ?? DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return member;
    }

    /// <summary>Seats the member in the office unless they already hold it.</summary>
    internal static void AddOffice(Leadership leadership, Guid memberKey, OfficeRole role)
    {
        var alreadyHolds = leadership.LeadershipHistories
            .Any(h => h.MemberKey == memberKey && h.Role == role && h.EndDate == null);
        if (!alreadyHolds)
        {
            leadership.LeadershipHistories.Add(new Office
            {
                MemberKey = memberKey,
                Role = role,
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow)
            });
        }
    }

    internal static async Task<AppUser?> EnsureUser(UserManager<AppUser> userManager, string email, string firstName, string lastName, UserRole role, string password)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                OnboardingStatus = OnboardingStatus.Active
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Failed to create user {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }

            await userManager.AddToRoleAsync(user, role.ToClaimValue());
        }
        return user;
    }
}
