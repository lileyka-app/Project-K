using ProjectK.Common.Contracts.Shared;

namespace ProjectK.BusinessLogic.Shared.Models;

public sealed record CacheScopeContextModel(
    Guid? UserId,
    Guid? KurinKey,
    IReadOnlyCollection<string> Roles)
{
    public static CacheScopeContextModel From(ICurrentUserContext currentUserContext)
    {
        return new CacheScopeContextModel(
            currentUserContext.UserId,
            currentUserContext.KurinKey,
            currentUserContext.Roles);
    }
}
