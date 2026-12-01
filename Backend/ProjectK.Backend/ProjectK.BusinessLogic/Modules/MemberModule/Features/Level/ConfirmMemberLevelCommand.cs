using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Dtos.MemberModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Level;

/// <summary>
/// The Звʼязковий confirms a senior ступінь the person entered for themselves; from then on it counts.
/// Who may is <see cref="PlastLevelConfirmationService"/>'s to say.
/// </summary>
public sealed record ConfirmMemberLevelCommand(Guid MemberKey, Guid PlastLevelHistoryKey) : IRequest<ServiceResult<PlastLevelHistoryDto>>;

internal sealed class ConfirmMemberLevelCommandHandler(
    PlastLevelConfirmationService confirmation)
    : IRequestHandler<ConfirmMemberLevelCommand, ServiceResult<PlastLevelHistoryDto>>
{
    public Task<ServiceResult<PlastLevelHistoryDto>> Handle(ConfirmMemberLevelCommand request, CancellationToken cancellationToken)
        => confirmation.ConfirmAsync(request.MemberKey, request.PlastLevelHistoryKey, cancellationToken);
}
