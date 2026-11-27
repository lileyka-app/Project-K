using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Account;

public sealed record GetAccountSettingsQuery(Guid UserKey) : IRequest<ServiceResult<AccountSettingsDto>>;

internal sealed class GetAccountSettingsQueryHandler : IRequestHandler<GetAccountSettingsQuery, ServiceResult<AccountSettingsDto>>
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IMemberModule _members;

    private readonly IPermissionContextService _access;

    public GetAccountSettingsQueryHandler(UserManager<AppUser> userManager, IMemberModule members, IPermissionContextService access)
    {
        _userManager = userManager;
        _members = members;
        _access = access;
    }

    public async Task<ServiceResult<AccountSettingsDto>> Handle(GetAccountSettingsQuery request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserKey.ToString());
        if (user == null)
        {
            return ServiceResult<AccountSettingsDto>.Failure(ResultType.NotFound, IdentityErrors.UserNotFound, "User not found.");
        }

        var roles = (await _access.ResolveAsync(user, cancellationToken)).Roles;
        var member = await _members.FindByAccountAsync(user.Id, cancellationToken);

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
