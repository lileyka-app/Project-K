using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.SavedAccount;

/// <summary>
/// The other accounts this browser is signed in to. The cookies are the credential, as for a
/// refresh: whoever holds a session may see whose it is, and nobody else can name one.
/// </summary>
public sealed record GetSavedAccountsQuery(IReadOnlyList<string> SavedTokens, IReadOnlyList<string> ActiveTokens)
    : IRequest<ServiceResult<SavedAccountsModel>>;

internal sealed class GetSavedAccountsQueryHandler(
    ISavedSessionService saved,
    ISessionService refreshTokens,
    UserManager<AppUser> userManager,
    IAccessContextService accessContextService,
    IMemberModule members,
    IBlobReadLinkService links)
    : IRequestHandler<GetSavedAccountsQuery, ServiceResult<SavedAccountsModel>>
{
    private readonly IAccessContextService _access = accessContextService;

    public async Task<ServiceResult<SavedAccountsModel>> Handle(GetSavedAccountsQuery request, CancellationToken cancellationToken)
    {
        var activeUsers = new HashSet<Guid>();
        foreach (var token in request.ActiveTokens.Distinct(StringComparer.Ordinal))
        {
            if (await refreshTokens.FindActiveAsync(token, cancellationToken) is { } session)
            {
                activeUsers.Add(session.UserId);
            }
        }

        var live = await saved.ReadAsync(request.SavedTokens, cancellationToken);
        var accounts = new List<SavedAccountDto>();
        var listed = new HashSet<Guid>(activeUsers);

        foreach (var userKey in live.Reverse().Select(session => session.UserKey))
        {
            if (!listed.Add(userKey))
            {
                continue;
            }

            // A suspended account keeps its row until the session expires, but it cannot be switched to.
            var user = await userManager.FindByIdAsync(userKey.ToString());
            if (user is null || !user.CanSignIn())
            {
                continue;
            }

            var access = await _access.ResolveAsync(user, cancellationToken);
            var member = await members.FindByAccountAsync(user.Id, cancellationToken);
            accounts.Add(new SavedAccountDto
            {
                UserKey = user.Id,
                MemberKey = member?.MemberKey,
                Email = user.Email ?? string.Empty,
                FullName = member?.FullName ?? string.Empty,
                ProfilePhotoUrl = links.For(member?.ProfilePhotoBlobName),
                IsPlastunka = member?.IsPlastunka ?? false,
                IsAdmin = access.IsAdmin,
                Roles = [.. access.Roles]
            });
        }

        accounts.Reverse();
        return new SavedAccountsModel(accounts, live);
    }
}
