using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Users;

public sealed record DeleteUserCommand(Guid UserId) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteUserCommandHandler : IRequestHandler<DeleteUserCommand, ServiceResult<Unit>>
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteUserCommandHandler(UserManager<AppUser> userManager, IUnitOfWork unitOfWork)
    {
        _userManager = userManager;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<Unit>> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null)
        {
            return ServiceResult<Unit>.Failure(ResultType.NotFound, IdentityErrors.UserNotFound, "User not found.");
        }

        // A mentor's assignments reference the account, so they go first — read by the mentor,
        // not the whole table filtered in memory.
        var assignments = (await _unitOfWork.MentorAssignments
            .GetByMentorUserKeyAsync(request.UserId, cancellationToken)).ToList();

        if (assignments.Count > 0)
        {
            foreach (var assignment in assignments)
            {
                _unitOfWork.MentorAssignments.Delete(assignment, cancellationToken);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        // Hard delete the user
        var result = await _userManager.DeleteAsync(user);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            return ServiceResult<Unit>.Failure(ResultType.InternalServerError, IdentityErrors.UserNotDeleted, $"Failed to delete user: {errors}");
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
