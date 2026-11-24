using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.SavedAccount;

/// <summary>
/// The other accounts this browser is signed in to. The cookies are the credential, as for a
/// refresh: whoever holds a session may see whose it is, and nobody else can name one.
/// </summary>
public sealed record GetSavedAccountsQuery(IReadOnlyList<string> SavedTokens, IReadOnlyList<string> ActiveTokens)
    : IRequest<ServiceResult<SavedAccountsModel>>;

internal sealed class GetSavedAccountsQueryHandler : IRequestHandler<GetSavedAccountsQuery, ServiceResult<SavedAccountsModel>>
{
    private readonly ISavedSessionService _saved;
    private readonly IRefreshTokenStoreService _refreshTokens;
    private readonly UserManager<AppUser> _userManager;
    private readonly IAccessContextService _access;
    private readonly IMemberModule _members;
    private readonly IBlobReadLinks _links;

    public GetSavedAccountsQueryHandler(
        ISavedSessionService saved,
        IRefreshTokenStoreService refreshTokens,
        UserManager<AppUser> userManager,
        IAccessContextService access,
        IMemberModule members,
        IBlobReadLinks links)
    {
        _saved = saved;
        _refreshTokens = refreshTokens;
        _userManager = userManager;
        _access = access;
        _members = members;
        _links = links;
    }

    public async Task<ServiceResult<SavedAccountsModel>> Handle(GetSavedAccountsQuery request, CancellationToken cancellationToken)
    {
        var activeUsers = new HashSet<Guid>();
        foreach (var token in request.ActiveTokens.Distinct(StringComparer.Ordinal))
        {
            if (await _refreshTokens.FindActiveAsync(token, cancellationToken) is { } session)
            {
                activeUsers.Add(session.UserId);
            }
        }

        var live = await _saved.ReadAsync(request.SavedTokens, cancellationToken);
        var accounts = new List<SavedAccountDto>();
        var listed = new HashSet<Guid>(activeUsers);

        foreach (var userKey in live.Reverse().Select(session => session.UserKey))
        {
            if (!listed.Add(userKey))
            {
                continue;
            }

            // A suspended account keeps its row until the session expires, but it cannot be switched to.
            var user = await _userManager.FindByIdAsync(userKey.ToString());
            if (user is null || !user.CanSignIn())
            {
                continue;
            }

            var access = await _access.ResolveAsync(user, cancellationToken);
            var member = await _members.FindByAccountAsync(user.Id, cancellationToken);
            accounts.Add(new SavedAccountDto
            {
                UserKey = user.Id,
                MemberKey = member?.MemberKey,
                Email = user.Email ?? string.Empty,
                FullName = member?.FullName ?? string.Empty,
                ProfilePhotoUrl = _links.For(member?.ProfilePhotoBlobName),
                IsAdmin = access.IsAdmin,
                Roles = [.. access.Roles]
            });
        }

        accounts.Reverse();
        return new ServiceResult<SavedAccountsModel>(ResultType.Success, new SavedAccountsModel(accounts, live));
    }
}
