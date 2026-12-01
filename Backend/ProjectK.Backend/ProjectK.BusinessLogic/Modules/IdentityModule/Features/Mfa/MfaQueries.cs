using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Mfa;

public sealed record GetMfaSetupQuery(Guid UserKey) : IRequest<ServiceResult<MfaSetupResponseDto>>;

internal sealed class GetMfaSetupQueryHandler(
    UserManager<AppUser> userManager,
    IQrCodeService qrCodes,
    UrlEncoder urlEncoder)
    : IRequestHandler<GetMfaSetupQuery, ServiceResult<MfaSetupResponseDto>>
{
    private const string AuthenticatorUriFormat = "otpauth://totp/{0}:{1}?secret={2}&issuer={0}&digits=6";

    public async Task<ServiceResult<MfaSetupResponseDto>> Handle(GetMfaSetupQuery request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.UserKey.ToString());
        if (user == null)
        {
            return ServiceResult<MfaSetupResponseDto>.Failure(ResultType.NotFound, IdentityErrors.UserNotFound, "User not found.");
        }

        var unformattedKey = await userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(unformattedKey))
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
            unformattedKey = await userManager.GetAuthenticatorKeyAsync(user);
        }

        var email = await userManager.GetEmailAsync(user);
        var authenticatorUri = string.Format(
            AuthenticatorUriFormat,
            urlEncoder.Encode("Project-K"),
            urlEncoder.Encode(email!),
            unformattedKey);

        var qrCodeBase64 = qrCodes.ToPngDataUrl(authenticatorUri);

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

internal sealed class GetMfaStatusQueryHandler(
    ICurrentUserContext currentUser,
    UserManager<AppUser> userManager,
    MfaEnforcementService policy)
    : IRequestHandler<GetMfaStatusQuery, ServiceResult<MfaStatusDto>>
{
    public async Task<ServiceResult<MfaStatusDto>> Handle(GetMfaStatusQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userKey)
        {
            return IdentityErrors.AccountMissing<MfaStatusDto>();
        }

        var user = await userManager.FindByIdAsync(userKey.ToString());
        if (user is null)
        {
            return ServiceResult<MfaStatusDto>.Failure(ResultType.NotFound, IdentityErrors.UserNotFound, "User not found.");
        }

        var isPrivileged = RolePermissionRules.GrantsWholeKurinManagement(currentUser.Roles ?? []);
        var isMfaRequired = isPrivileged && await policy.IsPrivilegedMfaRequiredAsync(cancellationToken);

        return new ServiceResult<MfaStatusDto>(
            ResultType.Success,
            new MfaStatusDto(user.TwoFactorEnabled, isMfaRequired));
    }
}
