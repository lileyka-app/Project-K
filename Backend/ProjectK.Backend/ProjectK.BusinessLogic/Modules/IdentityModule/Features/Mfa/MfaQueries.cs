using System.Text.Encodings.Web;
using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Mfa;

public sealed record GetMfaSetupQuery(Guid UserKey) : IRequest<ServiceResult<MfaSetupResponseDto>>;

internal sealed class GetMfaSetupQueryHandler : IRequestHandler<GetMfaSetupQuery, ServiceResult<MfaSetupResponseDto>>
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IQrCodeService _qrCodes;
    private readonly UrlEncoder _urlEncoder;
    private const string AuthenticatorUriFormat = "otpauth://totp/{0}:{1}?secret={2}&issuer={0}&digits=6";

    public GetMfaSetupQueryHandler(UserManager<AppUser> userManager, IQrCodeService qrCodes, UrlEncoder urlEncoder)
    {
        _userManager = userManager;
        _qrCodes = qrCodes;
        _urlEncoder = urlEncoder;
    }

    public async Task<ServiceResult<MfaSetupResponseDto>> Handle(GetMfaSetupQuery request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserKey.ToString());
        if (user == null)
        {
            return ServiceResult<MfaSetupResponseDto>.Failure(ResultType.NotFound, IdentityErrors.UserNotFound, "User not found.");
        }

        var unformattedKey = await _userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(unformattedKey))
        {
            await _userManager.ResetAuthenticatorKeyAsync(user);
            unformattedKey = await _userManager.GetAuthenticatorKeyAsync(user);
        }

        var email = await _userManager.GetEmailAsync(user);
        var authenticatorUri = string.Format(
            AuthenticatorUriFormat,
            _urlEncoder.Encode("Project-K"),
            _urlEncoder.Encode(email!),
            unformattedKey);

        var qrCodeBase64 = _qrCodes.ToPngDataUrl(authenticatorUri);

        return new ServiceResult<MfaSetupResponseDto>(
            ResultType.Success,
            new MfaSetupResponseDto(unformattedKey!, authenticatorUri, qrCodeBase64));
    }
}

/// <summary>
/// Whether the signed-in account has a second factor, and whether it has to. Enforcement is a
/// policy decision, not an account setting: holding a privileged office can make the second factor
/// mandatory for an account that had it switched off.
/// </summary>
public sealed record GetMfaStatusQuery : IRequest<ServiceResult<MfaStatusDto>>;

internal sealed class GetMfaStatusQueryHandler : IRequestHandler<GetMfaStatusQuery, ServiceResult<MfaStatusDto>>
{
    private readonly ICurrentUserContext _currentUser;
    private readonly UserManager<AppUser> _userManager;
    private readonly MfaEnforcementService _policy;

    public GetMfaStatusQueryHandler(
        ICurrentUserContext currentUser,
        UserManager<AppUser> userManager,
        MfaEnforcementService policy)
    {
        _currentUser = currentUser;
        _userManager = userManager;
        _policy = policy;
    }

    public async Task<ServiceResult<MfaStatusDto>> Handle(GetMfaStatusQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userKey)
        {
            return IdentityErrors.AccountMissing<MfaStatusDto>();
        }

        var user = await _userManager.FindByIdAsync(userKey.ToString());
        if (user is null)
        {
            return ServiceResult<MfaStatusDto>.Failure(ResultType.NotFound, IdentityErrors.UserNotFound, "User not found.");
        }

        var isPrivileged = RolePermissionRules.GrantsWholeKurinManagement(_currentUser.Roles ?? []);
        var isMfaRequired = isPrivileged && await _policy.IsPrivilegedMfaRequiredAsync(cancellationToken);

        return new ServiceResult<MfaStatusDto>(
            ResultType.Success,
            new MfaStatusDto(user.TwoFactorEnabled, isMfaRequired));
    }
}
