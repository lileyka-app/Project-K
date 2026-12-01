using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.DevTools;

/// <summary>
/// Steps the dev role switcher back out: the ticket names the administrator, the refresh tokens
/// are the borrowed session, which is ended so it does not outlive the test.
/// </summary>
public sealed record ReturnFromImpersonationCommand(string Ticket, IReadOnlyList<string> RefreshTokens) : IRequest<ServiceResult<LoginUserDto>>;

internal sealed class ReturnFromImpersonationCommandHandler(
    UserManager<AppUser> userManager,
    IJwtService jwtService,
    ISessionService refreshTokens,
    ILoginResponseService loginResponseService,
    IActivityLogService activityLogger)
    : IRequestHandler<ReturnFromImpersonationCommand, ServiceResult<LoginUserDto>>
{
    public async Task<ServiceResult<LoginUserDto>> Handle(ReturnFromImpersonationCommand request, CancellationToken cancellationToken)
    {
        var adminKey = string.IsNullOrWhiteSpace(request.Ticket) ? null : jwtService.ReadDevReturnTicket(request.Ticket);
        if (adminKey is null)
        {
            return ServiceResult<LoginUserDto>.Failure(ResultType.Unauthorized, IdentityErrors.InvalidTicket, "The return ticket is missing, expired or not one.");
        }

        var admin = await userManager.FindByIdAsync(adminKey.Value.ToString());
        if (admin is null || !await userManager.IsInRoleAsync(admin, SystemRoleRules.Admin))
        {
            return ServiceResult<LoginUserDto>.Failure(ResultType.Forbidden, IdentityErrors.NotAnAdministrator, "The ticket does not belong to an administrator.");
        }

        foreach (var token in request.RefreshTokens.Distinct(StringComparer.Ordinal))
        {
            await refreshTokens.RevokeAsync(token, cancellationToken);
        }

        var login = await loginResponseService.CreateAsync(admin, cancellationToken);

        activityLogger.LogAudit(
            action: "Dev.ImpersonateReturn",
            actorUserId: admin.Id,
            reason: "Dev role switcher: back to the administrator.");

        return new ServiceResult<LoginUserDto>(ResultType.Success, login);
    }
}
