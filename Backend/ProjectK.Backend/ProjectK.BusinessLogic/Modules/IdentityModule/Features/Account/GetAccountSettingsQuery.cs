using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Account;

public sealed record GetAccountSettingsQuery(Guid UserKey) : IRequest<ServiceResult<AccountSettingsDto>>;

internal sealed class GetAccountSettingsQueryHandler(
    UserManager<AppUser> userManager,
    IMemberModule members,
    IAccessContextService access)
    : IRequestHandler<GetAccountSettingsQuery, ServiceResult<AccountSettingsDto>>
{
    public async Task<ServiceResult<AccountSettingsDto>> Handle(GetAccountSettingsQuery request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.UserKey.ToString());
        if (user == null)
        {
            return ServiceResult<AccountSettingsDto>.Failure(ResultType.NotFound, IdentityErrors.UserNotFound, "User not found.");
        }

        var roles = (await access.ResolveAsync(user, cancellationToken)).Roles;
        var member = await members.FindByAccountAsync(user.Id, cancellationToken);

        var dto = new AccountSettingsDto(
            user.Id,
            member?.MemberKey,
            user.Email!,
            user.PhoneNumber,
            user.FirstName,
            user.LastName,
            roles.FirstOrDefault()!,
            user.TwoFactorEnabled);

        return new ServiceResult<AccountSettingsDto>(ResultType.Success, dto);
    }
}
