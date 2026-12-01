using ProjectK.BusinessLogic.Modules.MemberModule.Services;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Level;

/// <summary>
/// The Звʼязковий rejects a senior ступінь the person entered for themselves, and it leaves the card.
/// Who may is <see cref="PlastLevelConfirmationService"/>'s to say.
/// </summary>
public sealed record RejectMemberLevelCommand(Guid MemberKey, Guid PlastLevelHistoryKey) : IRequest<ServiceResult<Unit>>;

internal sealed class RejectMemberLevelCommandHandler(
    PlastLevelConfirmationService confirmation)
    : IRequestHandler<RejectMemberLevelCommand, ServiceResult<Unit>>
{
    public Task<ServiceResult<Unit>> Handle(RejectMemberLevelCommand request, CancellationToken cancellationToken)
        => confirmation.RejectAsync(request.MemberKey, request.PlastLevelHistoryKey, cancellationToken);
}
