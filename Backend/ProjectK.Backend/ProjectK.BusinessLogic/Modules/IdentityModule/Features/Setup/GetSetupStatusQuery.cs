using Microsoft.AspNetCore.Identity;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Setup;

public sealed record GetSetupStatusQuery() : IRequest<ServiceResult<SetupStatusDto>>;

internal sealed class GetSetupStatusQueryHandler(
    UserManager<AppUser> userManager)
    : IRequestHandler<GetSetupStatusQuery, ServiceResult<SetupStatusDto>>
{
    public async Task<ServiceResult<SetupStatusDto>> Handle(GetSetupStatusQuery request, CancellationToken cancellationToken)
    {
        var adminUsers = await userManager.GetUsersInRoleAsync(SystemRoleRules.Admin);
        var isInitialized = adminUsers.Any();
        return new ServiceResult<SetupStatusDto>(ResultType.Success, new SetupStatusDto(isInitialized));
    }
}
