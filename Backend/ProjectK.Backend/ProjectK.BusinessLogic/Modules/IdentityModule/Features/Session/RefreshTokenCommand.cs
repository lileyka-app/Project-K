using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.Shared;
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

internal sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, ServiceResult<RefreshTokenResponseDto>>
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IJwtService _jwtService;
    private readonly IRefreshTokenStoreService _refreshTokens;
    private readonly IAccessContextService _access;
    private readonly IAccessSnapshotService _snapshots;

    public RefreshTokenCommandHandler(
        UserManager<AppUser> userManager,
        IJwtService jwtService,
        IRefreshTokenStoreService refreshTokens,
        IAccessContextService access,
        IAccessSnapshotService snapshots)
    {
        _userManager = userManager;
        _jwtService = jwtService;
        _refreshTokens = refreshTokens;
        _access = access;
        _snapshots = snapshots;
    }

    public async Task<ServiceResult<RefreshTokenResponseDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var session = await _refreshTokens.FindActiveAsync(request.RefreshToken, cancellationToken);
        if (session is null)
        {
            return IdentityErrors.SessionEnded<RefreshTokenResponseDto>();
        }

        // Suspension ends every session when it is applied; this is the backstop for a token
        // issued in the gap, so a suspended account cannot keep a session alive by refreshing.
        var user = await _userManager.FindByIdAsync(session.UserId.ToString());
        if (user is null || !user.CanSignIn())
        {
            return IdentityErrors.SessionEnded<RefreshTokenResponseDto>();
        }

        // Spend the token first, and only continue if this call is the one that spent it. Two
        // refreshes racing on the same cookie both find it active a moment earlier; without this
        // both would mint a session, and the one whose response the browser discarded would stay
        // alive, unreachable and beyond the reach of logout.
        if (!await _refreshTokens.RevokeAsync(session.Token, cancellationToken))
        {
            return IdentityErrors.SessionEnded<RefreshTokenResponseDto>();
        }

        // A refresh is where a change of office reaches the token, so the roles are worked out
        // again rather than carried over — and worked out for the kurin the account is in now.
        var access = await _access.ResolveAsync(user, cancellationToken);

        var jwt = new RefreshTokenResponseDto
        {
            AccessToken = _jwtService.GenerateAccessToken(
                user.Id.ToString(),
                user.Email,
                access.Roles,
                access.KurinKey?.ToString(),
                user.TwoFactorEnabled),
            RefreshToken = _jwtService.GenerateRefreshToken(),
            // In the body as well as the token, so an open session learns of the change without
            // signing in again.
            Access = await _snapshots.CreateAsync(access, cancellationToken)
        };

        await _refreshTokens.IssueAsync(user.Id, jwt.RefreshToken.Token, jwt.RefreshToken.Expires, cancellationToken);

        return new ServiceResult<RefreshTokenResponseDto>(ResultType.Success, jwt);
    }
}
