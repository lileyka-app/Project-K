using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.DevTools;

/// <summary>
/// Signs the administrator in as one particular person: the one whose card is open. The sibling of
/// <c>ImpersonateRoleCommand</c>, for when the tester wants "this member", not "somebody with that office".
/// </summary>
public sealed record ImpersonateMemberCommand(Guid MemberKey) : IRequest<ServiceResult<DevImpersonationDto>>;

internal sealed class ImpersonateMemberCommandHandler(
    UserManager<AppUser> userManager,
    IMemberModule members,
    IKurinModule memberships,
    ILoginResponseService loginResponseService,
    IJwtService jwtService,
    ICurrentUserContext currentUser,
    IActivityLogService activityLogger)
    : IRequestHandler<ImpersonateMemberCommand, ServiceResult<DevImpersonationDto>>
{
    /// <summary>What the answer calls the seat when it is a named person rather than an office.</summary>
    public const string PersonRole = "Person";

    public async Task<ServiceResult<DevImpersonationDto>> Handle(ImpersonateMemberCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorKey || !currentUser.IsAdmin())
        {
            return ServiceResult.Forbidden(IdentityErrors.AdminOnly, "Only an administrator can step into another account.");
        }

        var person = await members.FindAsync(request.MemberKey, cancellationToken);
        if (person is null)
        {
            return ServiceResult.NotFound(IdentityErrors.NoSuchMember, "There is no such member.");
        }

        var target = person.UserKey is { } accountKey ? await userManager.FindByIdAsync(accountKey.ToString()) : null;
        if (target is null || !target.CanSignIn())
        {
            return ServiceResult.NotFound(IdentityErrors.NoAccountForMember, $"{person.FullName} has no account to sign in as.");
        }

        if (target.Id == actorKey || await userManager.IsInRoleAsync(target, SystemRoleRules.Admin))
        {
            return ServiceResult.Conflict(IdentityErrors.AdminAccount, "That account is an administrator already.");
        }

        // Land where the tester is looking when the person stands there too; otherwise in the
        // person's own kurin, so the borrowed session opens on something rather than on a chooser.
        var kurins = await memberships.GetKurinKeysForAccountAsync(target.Id, cancellationToken);
        Guid kurinKey;
        if (currentUser.KurinKey is { } onScreen && kurins.Contains(onScreen))
        {
            kurinKey = onScreen;
        }
        else if (kurins.Count > 0)
        {
            kurinKey = kurins.First();
        }
        else
        {
            kurinKey = (await memberships.GetCurrentKurinKeysForMemberAsync(person.MemberKey, cancellationToken)).FirstOrDefault();
        }

        target.ActiveKurinKey = kurinKey;
        await userManager.UpdateAsync(target);

        var login = await loginResponseService.CreateAsync(target, cancellationToken);
        var ticket = jwtService.GenerateDevReturnTicket(actorKey);

        activityLogger.LogAudit(
            action: "Dev.Impersonate",
            actorUserId: actorKey,
            targetUserId: target.Id,
            reason: $"Dev role switcher: member {person.MemberKey} in kurin {kurinKey}.");

        return new DevImpersonationDto(login, ticket, PersonRole, kurinKey);
    }
}
