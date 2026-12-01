using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Users;

public sealed class GetAllUsersQuery : IRequest<ServiceResult<IEnumerable<UserDto>>>
{
}

internal sealed class GetAllUsersQueryHandler : IRequestHandler<GetAllUsersQuery, ServiceResult<IEnumerable<UserDto>>>
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IKurinModule _kurin;

    public GetAllUsersQueryHandler(
        UserManager<AppUser> userManager,
        IUnitOfWork unitOfWork,
        IKurinModule memberships)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
        _kurin = memberships;
    }
    public async Task<ServiceResult<IEnumerable<UserDto>>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await _unitOfWork.Users.GetAllAsync(cancellationToken);

        // Where each account stands is read from membership in one go. The row shows a single
        // kurin because that is the shape of the list; someone standing in two is shown in the
        // one they joined most recently.
        var standing = await _kurin.GetCurrentForAccountsAsync(
            users.Select(user => user.Id).ToList(),
            cancellationToken);

        var kraiOf = (await _unitOfWork.Kurins.GetAllAsync(cancellationToken))
            .ToDictionary(kurin => kurin.KurinKey, kurin => kurin.KraiCode);

        List<UserDto> result = [];
        foreach (var user in users)
        {
            var isAdmin = await _userManager.IsInRoleAsync(user, SystemRoleRules.Admin);
            var here = standing.TryGetValue(user.Id, out var current) ? current.FirstOrDefault() : null;
            UserDto userDto = new()
            {
                UserId = user.Id,
                KurinKey = here?.KurinKey,
                KurinNumber = here?.KurinNumber,
                KurinBranch = here?.Branch,
                KurinBranches = here is null ? null : here.KurinBranches ?? [new KurinNumberingDto(here.Branch, here.KurinNumber)],
                KurinNamedAfter = here?.KurinNamedAfter,
                KurinKraiCode = here is not null && kraiOf.TryGetValue(here.KurinKey, out var krai) ? krai : null,
                Email = user.Email!,
                // Admin panel manages the system role only; offices are shown elsewhere.
                Role = isAdmin ? SystemRoleRules.Admin : SystemRoleRules.Member,
                TwoFactorEnabled = user.TwoFactorEnabled,
                IsSuspended = !user.CanSignIn(),
                FirstName = user.FirstName,
                LastName = user.LastName
            };
            result.Add(userDto);
        }
        return new ServiceResult<IEnumerable<UserDto>>(ResultType.Success, result);
    }
}

public sealed record GetUserQuery(Guid UserKey) : IRequest<ServiceResult<UserDto>>;

internal sealed class GetUserQueryHandler : IRequestHandler<GetUserQuery, ServiceResult<UserDto>>
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IKurinModule _kurin;

    public GetUserQueryHandler(UserManager<AppUser> userManager, IKurinModule memberships)
    {
        _userManager = userManager;
        _kurin = memberships;
    }

    public async Task<ServiceResult<UserDto>> Handle(GetUserQuery request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserKey.ToString());
        if (user == null)
        {
            return ServiceResult<UserDto>.Failure(ResultType.NotFound, IdentityErrors.UserNotFound, "User not found.");
        }

        // The kurin comes from membership; the account record's own copy is a snapshot from the
        // day it was opened and is not kept up to date.
        var here = (await _kurin.GetCurrentForAccountAsync(user.Id, cancellationToken)).FirstOrDefault();

        // Only the system role is shown here; offices belong to a kurin and are asked for per kurin.
        var isAdmin = await _userManager.IsInRoleAsync(user, SystemRoleRules.Admin);

        var userDto = new UserDto
        {
            UserId = user.Id,
            KurinKey = here?.KurinKey,
            KurinNumber = here?.KurinNumber,
            KurinBranch = null,
            KurinBranches = null,
            KurinNamedAfter = null,
            KurinKraiCode = null,
            Email = user.Email!,
            Role = isAdmin ? SystemRoleRules.Admin : SystemRoleRules.Member,
            TwoFactorEnabled = user.TwoFactorEnabled,
            IsSuspended = !user.CanSignIn(),
            FirstName = user.FirstName,
            LastName = user.LastName
        };

        return new ServiceResult<UserDto>(ResultType.Success, userDto);
    }
}
