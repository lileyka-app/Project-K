using Microsoft.AspNetCore.Identity;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// Works out what an account may do in the kurin it is currently in. Every token minted, every
/// "is this person privileged" question and every screen that shows someone's role goes through
/// here, so there is exactly one answer and it is always kurin-aware.
/// <para>
/// It replaces reading identity roles. Those said what a person was <i>anywhere</i>, which stopped
/// being a sensible thing to say the moment a person could belong to two kurins.
/// </para>
/// </summary>
internal interface IPermissionContextService
{
    /// <summary>
    /// The account's roles and scope as things stand. The kurin is the one the account is scoped
    /// into; offices held elsewhere do not count towards it.
    /// </summary>
    Task<PermissionContextModel> ResolveAsync(Guid userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The same for an account already loaded. The sign-in paths have one in hand and would
    /// otherwise fetch it a second time to answer a question they could already answer.
    /// </summary>
    Task<PermissionContextModel> ResolveAsync(AppUser user, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
internal sealed class PermissionContextService : IPermissionContextService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IKurinModule _kurin;
    private readonly IUnitOfWork _unitOfWork;

    public PermissionContextService(
        UserManager<AppUser> userManager,
        IKurinModule offices,
        IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _kurin = offices;
        _unitOfWork = unitOfWork;
    }

    public async Task<PermissionContextModel> ResolveAsync(Guid userKey, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userKey.ToString());
        return user is null
            ? PermissionContextModel.None(userKey)
            : await ResolveAsync(user, cancellationToken);
    }

    /// <summary>
    /// The same for a user already in hand — the sign-in paths have just loaded one, and looking it
    /// up again by key would be a second round trip for an answer they are holding.
    /// </summary>
    public async Task<PermissionContextModel> ResolveAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { SystemRoleRules.Member };

        // The identity store is down to one role that means anything: Admin is granted to a person,
        // not to a person-in-a-kurin, and is the only thing that outlives the kurin they are in.
        if (await _userManager.IsInRoleAsync(user, SystemRoleRules.Admin))
        {
            roles.Add(SystemRoleRules.Admin);
        }

        // The account's choice is a bare key with no foreign key behind it, so it can outlive the
        // kurin: a deleted kurin, or one the seeder rebuilt under a new key. Honouring it then means
        // signing the person in to a kurin that is not there — a scope with nothing in it and, for
        // anyone but an admin, no way to step out (STAB-05). A choice that no longer exists is
        // treated as no choice at all.
        var chosen = user.ResolveScopeKurinKey();
        if (chosen.HasValue && !await _unitOfWork.Kurins.ExistsAsync(chosen.Value, cancellationToken))
        {
            chosen = null;
        }

        var (kurinKey, offices) = chosen.HasValue
            ? (chosen, await _kurin.GetForAccountInKurinAsync(user.Id, chosen.Value, cancellationToken))
            : await WhereTheyStandAsync(user.Id, cancellationToken);

        foreach (var office in offices)
        {
            roles.Add(SystemRoleRules.ForOffice(office.Type, office.Role));
        }

        return new PermissionContextModel(user.Id, kurinKey, [.. roles]);
    }

    /// <summary>
    /// Where an account stands when it has never said. The record used to answer this itself
    /// (<c>AppUser.KurinKey</c>); since belonging moved to membership, nothing writes that field any
    /// more, and without this a person who has simply never used the switcher signs in belonging
    /// nowhere — no kurin, and none of the rights their office gives them there.
    /// <para>
    /// With one membership there is nothing to choose. With several, the kurin where they actually
    /// hold an office wins: a виховник of one kurin and a plain member of another is put among the
    /// people they answer for, not wherever they happened to join last. Failing that, the newest —
    /// somewhere real, with the switcher one click away, beats nowhere. An explicit choice is
    /// remembered on the account and never reaches this method again.
    /// </para>
    /// </summary>
    private async Task<(Guid? KurinKey, IReadOnlyCollection<OfficeModel> Offices)> WhereTheyStandAsync(
        Guid userKey,
        CancellationToken cancellationToken)
    {
        var memberships = await _kurin.GetCurrentForAccountAsync(userKey, cancellationToken);
        var newestFirst = memberships
            .OrderByDescending(membership => membership.JoinedAtUtc)
            .ToList();

        if (newestFirst.Count == 0)
        {
            return (null, []);
        }

        foreach (var kurinKey in newestFirst.Select(membership => membership.KurinKey))
        {
            var offices = await _kurin.GetForAccountInKurinAsync(userKey, kurinKey, cancellationToken);
            if (offices.Count > 0)
            {
                return (kurinKey, offices);
            }
        }

        return (newestFirst[0].KurinKey, []);
    }
}
