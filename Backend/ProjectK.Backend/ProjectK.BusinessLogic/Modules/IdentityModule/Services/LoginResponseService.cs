using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

internal interface ILoginResponseService
{
    Task<LoginUserDto> CreateAsync(AppUser user, CancellationToken cancellationToken);
}

internal sealed class LoginResponseService : ILoginResponseService
{
    private readonly IAccessContextService _access;
    private readonly IJwtService _jwtService;
    private readonly IMemberModule _members;
    private readonly ISessionService _refreshTokens;
    private readonly IPermissionService _permissions;

    public LoginResponseService(
        IAccessContextService access,
        IJwtService jwtService,
        IMemberModule members,
        ISessionService refreshTokens,
        IPermissionService permissions)
    {
        _access = access;
        _jwtService = jwtService;
        _members = members;
        _refreshTokens = refreshTokens;
        _permissions = permissions;
    }

    public async Task<LoginUserDto> CreateAsync(AppUser user, CancellationToken cancellationToken)
    {
        // What this person may do is answered for the kurin they are in, not for the account.
        // Sign in, refresh and switching kurin all ask the same question here.
        var access = await _access.ResolveAsync(user, cancellationToken);

        var jwt = new JwtResponseDto
        {
            AccessToken = _jwtService.GenerateAccessToken(user.Id.ToString(), user.Email!, access.Roles, access.KurinKey?.ToString(), user.TwoFactorEnabled),
            RefreshToken = _jwtService.GenerateRefreshToken()
        };

        // Adds a session rather than replacing the account's one token: signing in here must not
        // sign the same person out somewhere else.
        await _refreshTokens.IssueAsync(user.Id, jwt.RefreshToken.Token, jwt.RefreshToken.Expires, cancellationToken);

        var member = await _members.FindByAccountAsync(user.Id, cancellationToken);

        var snapshot = await _permissions.CreateSnapshotAsync(access, cancellationToken);

        return new LoginUserDto
        {
            UserKey = user.Id,
            MemberKey = member?.MemberKey,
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
