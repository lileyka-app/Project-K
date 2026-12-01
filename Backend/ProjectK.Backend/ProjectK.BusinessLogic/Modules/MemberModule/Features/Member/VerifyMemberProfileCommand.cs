using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Dtos.MemberModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;

public sealed record VerifyMemberProfileCommand(Guid MemberKey, string? Note = null) : IRequest<ServiceResult<MemberDto>>;

internal sealed class VerifyMemberProfileCommandHandler(
    IMemberProfileVerificationService service)
    : IRequestHandler<VerifyMemberProfileCommand, ServiceResult<MemberDto>>
{
    public Task<ServiceResult<MemberDto>> Handle(VerifyMemberProfileCommand request, CancellationToken cancellationToken)
        => service.VerifyAsync(request.MemberKey, request.Note, cancellationToken);
}
