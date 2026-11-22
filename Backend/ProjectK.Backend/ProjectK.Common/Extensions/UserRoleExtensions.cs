using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.Common.Extensions;

public static class UserRoleExtensions
{
    public static string ToClaimValue(this UserRole role) => role.ToString();
}
