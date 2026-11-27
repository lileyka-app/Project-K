using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Leadership;

public sealed record GetKurinKvMembersQuery(Guid kurinKey) : IRequest<ServiceResult<IEnumerable<MemberLookupDto>>>;

internal sealed class GetKurinKvMembersQueryHandler : IRequestHandler<GetKurinKvMembersQuery, ServiceResult<IEnumerable<MemberLookupDto>>>
{
    private readonly IUnitOfWork _uow;
    private readonly IBlobReadLinkService _links;
    public GetKurinKvMembersQueryHandler(IUnitOfWork uow, IBlobReadLinkService links)
    {
        _uow = uow;
        _links = links;
    }

    public async Task<ServiceResult<IEnumerable<MemberLookupDto>>> Handle(GetKurinKvMembersQuery request, CancellationToken cancellationToken)
    {
        // One row per КВ seat, then every виховник not seated, named by the office each counts as.
        var kvMembers = MentorOfficeRules.KvWithMentors(
            await _uow.Leaderships.GetOfficeHoldersAsync(request.kurinKey, LeadershipType.KV, cancellationToken),
            await _uow.MentorAssignments.GetActiveMentorsInKurinAsync(request.kurinKey, cancellationToken))
            .Select(holder => holder.ToLookupDto())
            .ToList();

        return new ServiceResult<IEnumerable<MemberLookupDto>>(ResultType.Success, kvMembers.WithPhotoLinks(_links));
    }
}
