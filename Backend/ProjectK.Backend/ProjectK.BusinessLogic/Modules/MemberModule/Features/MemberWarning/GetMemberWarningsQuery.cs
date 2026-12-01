using ProjectK.Common.Dtos.MemberModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.MemberWarning;

public sealed class GetMemberWarningsQuery : IRequest<ServiceResult<IEnumerable<MemberWarningDto>>>
{
    public GetMemberWarningsQuery(Guid memberKey)
    {
        MemberKey = memberKey;
    }

    public Guid MemberKey { get; }
}

internal sealed class GetMemberWarningsQueryHandler(
    IUnitOfWork unitOfWork)
    : IRequestHandler<GetMemberWarningsQuery, ServiceResult<IEnumerable<MemberWarningDto>>>
{
    public async Task<ServiceResult<IEnumerable<MemberWarningDto>>> Handle(GetMemberWarningsQuery request, CancellationToken cancellationToken)
    {
        var member = await unitOfWork.Members.GetByKeyAsync(request.MemberKey, cancellationToken);
        if (member is null)
        {
            return ServiceResult<IEnumerable<MemberWarningDto>>.Failure(ResultType.NotFound, MemberErrors.MemberNotFound, "No such member.");
        }

        var warnings = await unitOfWork.MemberWarnings.GetByMemberKeyAsync(request.MemberKey, cancellationToken);

        var response = warnings.OrderByDescending(w => w.IssuedAtUtc).Select(MemberWarningMapping.ToDto).ToList();

        return new ServiceResult<IEnumerable<MemberWarningDto>>(ResultType.Success, response);
    }
}

