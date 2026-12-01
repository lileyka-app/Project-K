using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Dtos.MemberModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;

public sealed record ResetMemberProfileVerificationCommand(Guid MemberKey) : IRequest<ServiceResult<MemberDto>>;

internal sealed class ResetMemberProfileVerificationCommandHandler(
    IMemberProfileVerificationService service)
    : IRequestHandler<ResetMemberProfileVerificationCommand, ServiceResult<MemberDto>>
{
    public Task<ServiceResult<MemberDto>> Handle(ResetMemberProfileVerificationCommand request, CancellationToken cancellationToken)
        => service.ResetAsync(request.MemberKey, cancellationToken);
}
