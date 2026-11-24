using Microsoft.AspNetCore.Identity;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>Who asked for a branch, by the name their account carries.</summary>
internal sealed class KurinBranchRequesterService
{
    private readonly UserManager<AppUser> _users;

    public KurinBranchRequesterService(UserManager<AppUser> users)
    {
        _users = users;
    }

    /// <summary>The requester's name; null when the account is gone.</summary>
    public async Task<string?> NameOfAsync(KurinBranchRequest request)
        => await _users.FindByIdAsync(request.RequestedByUserKey.ToString()) is { } user
            ? PersonRules.FirstLast(user.FirstName, user.LastName)
            : null;
}
