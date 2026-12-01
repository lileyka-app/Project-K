using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Session;

public sealed class RefreshTokenCommand : IRequest<ServiceResult<RefreshTokenResponseDto>>
{
    public string RefreshToken { get; set; }

    public RefreshTokenCommand(string refreshToken)
    {
        RefreshToken = refreshToken;
    }
}

internal sealed class RefreshTokenCommandHandler(
    UserManager<AppUser> userManager,
    IJwtService jwtService,
    ISessionService refreshTokens,
    IAccessContextService access,
    IPermissionService permissions)
    : IRequestHandler<RefreshTokenCommand, ServiceResult<RefreshTokenResponseDto>>
{
    private readonly IAccessContextService _access = access;

    public async Task<ServiceResult<RefreshTokenResponseDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var session = await refreshTokens.FindActiveAsync(request.RefreshToken, cancellationToken);
        if (session is null)
        {
            return IdentityErrors.SessionEnded<RefreshTokenResponseDto>();
        }

        // Suspension ends every session when it is applied; this is the backstop for a token
        // issued in the gap, so a suspended account cannot keep a session alive by refreshing.
        var user = await userManager.FindByIdAsync(session.UserId.ToString());
        if (user is null || !user.CanSignIn())
        {
            return IdentityErrors.SessionEnded<RefreshTokenResponseDto>();
        }

        // Spend the token first, and only continue if this call is the one that spent it. Two
        // refreshes racing on the same cookie both find it active a moment earlier; without this
        // both would mint a session, and the one whose response the browser discarded would stay
        // alive, unreachable and beyond the reach of logout.
        if (!await refreshTokens.RevokeAsync(session.Token, cancellationToken))
        {
            return IdentityErrors.SessionEnded<RefreshTokenResponseDto>();
        }

        // A refresh is where a change of office reaches the token, so the roles are worked out
        // again rather than carried over — and worked out for the kurin the account is in now.
        var access = await _access.ResolveAsync(user, cancellationToken);

        var jwt = new RefreshTokenResponseDto
        {
            AccessToken = jwtService.GenerateAccessToken(
                user.Id.ToString(),
                user.Email,
                access.Roles,
                access.KurinKey?.ToString(),
                user.TwoFactorEnabled),
            RefreshToken = jwtService.GenerateRefreshToken(),
            // In the body as well as the token, so an open session learns of the change without
            // signing in again.
            Access = await permissions.CreateSnapshotAsync(access, cancellationToken)
        };

        await refreshTokens.IssueAsync(user.Id, jwt.RefreshToken.Token, jwt.RefreshToken.Expires, cancellationToken);

        return new ServiceResult<RefreshTokenResponseDto>(ResultType.Success, jwt);
    }
}
