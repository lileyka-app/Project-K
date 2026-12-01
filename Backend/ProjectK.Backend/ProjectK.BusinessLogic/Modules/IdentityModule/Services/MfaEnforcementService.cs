using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

internal sealed class MfaEnforcementService(
    IHostEnvironment environment,
    IConfiguration configuration,
    ISystemSettingsService systemSettings)
{
    public async Task<bool> IsPrivilegedMfaRequiredAsync(CancellationToken cancellationToken = default)
    {
        // All bypasses below apply to LAN/test tiers only. Production and Staging ignore them outright,
        // so e.g. a stray E2E__BypassPrivilegedMfa in a deployed env file can never disable privileged MFA.
        var isNonProdEnv = !environment.IsProduction() && !environment.IsStaging();

        var isBypassed = isNonProdEnv
            && (environment.IsDevelopment()
                || configuration.GetValue<bool>("E2E:BypassPrivilegedMfa", false)
                || (environment.EnvironmentName == "SelfHost"
                    && !await systemSettings.GetBoolAsync(
                        SystemSettingRules.EnforcePrivilegedMfa,
                        defaultValue: false,
                        cancellationToken)));

        return !isBypassed;
    }
}
