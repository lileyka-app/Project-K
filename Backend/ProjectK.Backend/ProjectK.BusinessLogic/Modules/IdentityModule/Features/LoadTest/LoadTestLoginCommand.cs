using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.LoadTest;

/// <summary>
/// Mints a token for the load-test account without a password. Guarded by <c>LoadTestLoginKey</c>,
/// which ships blank — a blank key disables the whole thing. It has its own secret rather than
/// sharing the rate limiter's bypass key, so letting a monitor past the limiter cannot also open
/// a login.
/// </summary>
public sealed record LoadTestLoginCommand(string ApiKey) : IRequest<ServiceResult<LoadTestSessionDto>>;

internal sealed class LoadTestLoginCommandHandler(
    IConfiguration configuration,
    UserManager<AppUser> userManager,
    IJwtService jwtService,
    IAccessContextService access)
    : IRequestHandler<LoadTestLoginCommand, ServiceResult<LoadTestSessionDto>>
{
    public const string LoadTestAccountEmail = "loadtest@projectk.com";

    public async Task<ServiceResult<LoadTestSessionDto>> Handle(LoadTestLoginCommand request, CancellationToken cancellationToken)
    {
        var expectedKey = configuration["LoadTestLoginKey"];
        if (string.IsNullOrEmpty(expectedKey) || !SecretRules.Matches(request.ApiKey, expectedKey))
        {
            return ServiceResult<LoadTestSessionDto>.Failure(
                ResultType.Unauthorized, IdentityErrors.InvalidApiKey, "Invalid or disabled load test API key.");
        }

        var user = await userManager.FindByEmailAsync(LoadTestAccountEmail);
        if (user is null)
        {
            return ServiceResult<LoadTestSessionDto>.Failure(ResultType.NotFound, IdentityErrors.UserNotFound, "Load test user not found.");
        }

        var context = await access.ResolveAsync(user, cancellationToken);
        var token = jwtService.GenerateAccessToken(
            user.Id.ToString(), user.Email!, context.Roles, context.KurinKey?.ToString(), user.TwoFactorEnabled);

        return new ServiceResult<LoadTestSessionDto>(ResultType.Success, new LoadTestSessionDto(token));
    }
}
