using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Services;

/// <summary>
/// Resolves agenda creator display names. Most creators are members (resolved cheaply from the member
/// list); creators without a member record in this kurin — e.g. an admin — are looked up through the
/// app user so authorship still shows.
/// </summary>
internal sealed class AgendaCreatorService
{
    private readonly UserManager<AppUser> _userManager;

    public AgendaCreatorService(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    /// <summary>The names the members gave, filled in with the accounts that have no member record here.</summary>
    public async Task<IReadOnlyDictionary<Guid, string>> ResolveAsync(
        IReadOnlyDictionary<Guid, string> fromMembers,
        IEnumerable<AgendaItem> items,
        CancellationToken cancellationToken)
    {
        var names = new Dictionary<Guid, string>(fromMembers);

        foreach (var key in AgendaCreatorRules.AccountsNamedBy(items).Where(key => !names.ContainsKey(key)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var user = await _userManager.FindByIdAsync(key.ToString());
            if (user is null)
            {
                continue;
            }

            var fullName = PersonRules.FirstLast(user.FirstName, user.LastName);
            names[key] = string.IsNullOrWhiteSpace(fullName) ? (user.Email ?? "—") : fullName;
        }

        return names;
    }
}
