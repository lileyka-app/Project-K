using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

internal interface ILoginResponseService
{
    Task<LoginUserDto> CreateAsync(AppUser user, CancellationToken cancellationToken);
}

internal sealed class LoginResponseService(
    IAccessContextService accessContextService,
    IJwtService jwtService,
    IMemberModule members,
    ISessionService refreshTokens,
    IPermissionService permissions)
    : ILoginResponseService
{
    private readonly IAccessContextService _access = accessContextService;

    public async Task<LoginUserDto> CreateAsync(AppUser user, CancellationToken cancellationToken)
    {
        // What this person may do is answered for the kurin they are in, not for the account.
        // Sign in, refresh and switching kurin all ask the same question here.
        var access = await _access.ResolveAsync(user, cancellationToken);

        var jwt = new JwtResponseDto
        {
            AccessToken = jwtService.GenerateAccessToken(user.Id.ToString(), user.Email!, access.Roles, access.KurinKey?.ToString(), user.TwoFactorEnabled),
            RefreshToken = jwtService.GenerateRefreshToken()
        };

        // Adds a session rather than replacing the account's one token: signing in here must not
        // sign the same person out somewhere else.
        await refreshTokens.IssueAsync(user.Id, jwt.RefreshToken.Token, jwt.RefreshToken.Expires, cancellationToken);

        var member = await members.FindByAccountAsync(user.Id, cancellationToken);

        var snapshot = await permissions.CreateSnapshotAsync(access, cancellationToken);

        return new LoginUserDto
        {
            UserKey = user.Id,
            MemberKey = member?.MemberKey,
            IsPlastunka = member?.IsPlastunka ?? false,
            Email = user.Email!,
            IsAdmin = snapshot.IsAdmin,
            Permissions = snapshot.Permissions,
            Roles = snapshot.Roles,
            KurinKey = snapshot.KurinKey,
            RequiresMfa = false,
            Tokens = jwt
        };
    }
}
