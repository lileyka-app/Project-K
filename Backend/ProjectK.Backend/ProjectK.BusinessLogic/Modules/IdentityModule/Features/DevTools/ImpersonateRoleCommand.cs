using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.DevTools;

/// <summary>
/// Signs the administrator in as somebody who holds <paramref name="Role"/> in the kurin, with a
/// ticket that brings them back. A testing tool: it exists only on the local tiers, where the
/// controller that sends it is part of the application at all.
/// </summary>
public sealed record ImpersonateRoleCommand(DevRole Role, Guid? KurinKey) : IRequest<ServiceResult<DevImpersonationDto>>;

internal sealed class ImpersonateRoleCommandHandler(
    UserManager<AppUser> userManager,
    IUnitOfWork unitOfWork,
    DemoSeatService seats,
    ILoginResponseService loginResponseService,
    IJwtService jwtService,
    ICurrentUserContext currentUser,
    IActivityLogService activityLogger)
    : IRequestHandler<ImpersonateRoleCommand, ServiceResult<DevImpersonationDto>>
{
    public async Task<ServiceResult<DevImpersonationDto>> Handle(ImpersonateRoleCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actorKey || !currentUser.IsAdmin())
        {
            return ServiceResult<DevImpersonationDto>.Failure(ResultType.Forbidden, IdentityErrors.AdminOnly, "Only an administrator can step into another role.");
        }

        // The kurin the admin is looking at, else the demo kurin: the tool is for testing a
        // feature quickly, and "the kurin on screen" is what a tester means.
        var kurinKey = request.KurinKey ?? currentUser.KurinKey;
        if (kurinKey is null)
        {
            var demoKurin = await unitOfWork.Kurins.GetByNumberAsync(Krai.Ukraine, 1, cancellationToken);
            kurinKey = demoKurin?.KurinKey;
        }

        if (kurinKey is null)
        {
            return ServiceResult<DevImpersonationDto>.Failure(ResultType.NotFound, IdentityErrors.NoKurin, "There is no kurin to step into.");
        }

        var target = await seats
            .FindAsync(request.Role, kurinKey.Value, actorKey, cancellationToken);
        if (target is null)
        {
            return ServiceResult<DevImpersonationDto>.Failure(
                ResultType.NotFound,
                IdentityErrors.NoAccountForRole,
                $"Nobody in this kurin holds {request.Role} with an account to sign in as.");
        }

        // Land them in this kurin even when the person belongs to several.
        target.ActiveKurinKey = kurinKey;
        await userManager.UpdateAsync(target);

        var login = await loginResponseService.CreateAsync(target, cancellationToken);
        var ticket = jwtService.GenerateDevReturnTicket(actorKey);

        activityLogger.LogAudit(
            action: "Dev.Impersonate",
            actorUserId: actorKey,
            targetUserId: target.Id,
            reason: $"Dev role switcher: {request.Role} in kurin {kurinKey}.");

        return new ServiceResult<DevImpersonationDto>(
            ResultType.Success,
            new DevImpersonationDto(login, ticket, request.Role.ToString(), kurinKey.Value));
    }
}
