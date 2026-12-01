using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Leadership;
using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MentorAssignment;

public sealed record GetGroupMentorsQuery(Guid GroupKey) : IRequest<ServiceResult<IEnumerable<MemberLookupDto>>>;

internal sealed class GetGroupMentorsQueryHandler : IRequestHandler<GetGroupMentorsQuery, ServiceResult<IEnumerable<MemberLookupDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;
    private readonly IBlobReadLinkService _links;

    public GetGroupMentorsQueryHandler(IUnitOfWork unitOfWork, IMemberModule members, IBlobReadLinkService links)
    {
        _unitOfWork = unitOfWork;
        _members = members;
        _links = links;
    }

    public async Task<ServiceResult<IEnumerable<MemberLookupDto>>> Handle(GetGroupMentorsQuery request, CancellationToken cancellationToken)
    {
        var assignments = await _unitOfWork.MentorAssignments.GetByGroupKeyAsync(request.GroupKey, cancellationToken);
        var activeAssignments = assignments.Where(a => a.RevokedAtUtc == null).ToList();

        var mentorMembers = new List<MemberSummaryModel>();
        foreach (var assignment in activeAssignments)
        {
            var member = await _members.FindByAccountAsync(assignment.MentorUserKey, cancellationToken);
            if (member != null)
            {
                mentorMembers.Add(member);
            }
        }

        var uniqueMentors = mentorMembers
            .GroupBy(m => m.MemberKey)
            .Select(g => g.First())
            .ToList();

        var response = uniqueMentors.Select(mentor => mentor.ToLookupDto(_links)).ToList();
        return new ServiceResult<IEnumerable<MemberLookupDto>>(ResultType.Success, response);
    }
}

public sealed record GetKurinMentorAssignmentsQuery(Guid KurinKey) : IRequest<ServiceResult<IEnumerable<MentorAssignmentDto>>>;

internal sealed class GetKurinMentorAssignmentsQueryHandler : IRequestHandler<GetKurinMentorAssignmentsQuery, ServiceResult<IEnumerable<MentorAssignmentDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMembershipService _memberships;

    private readonly IBlobReadLinkService _links;
    private readonly IKurinService _kurins;

    public GetKurinMentorAssignmentsQueryHandler(IUnitOfWork unitOfWork, IMembershipService memberships, IBlobReadLinkService links, IKurinService kurins)
    {
        _unitOfWork = unitOfWork;
        _memberships = memberships;
        _links = links;
        _kurins = kurins;
    }

    public async Task<ServiceResult<IEnumerable<MentorAssignmentDto>>> Handle(GetKurinMentorAssignmentsQuery request, CancellationToken cancellationToken)
    {
        var assignments = await _unitOfWork.MentorAssignments.GetByKurinKeyAsync(request.KurinKey, cancellationToken);
        var memberLookup = (await _memberships.GetLookupByKurinAsync(request.KurinKey, cancellationToken))
            .WithPhotoLinks(_links)
            .Where(member => member.UserKey.HasValue)
            .ToDictionary(member => member.UserKey!.Value);
        var groupNames = await _kurins.GetGroupNamesAsync(request.KurinKey, cancellationToken);
        var response = new List<MentorAssignmentDto>();

        foreach (var assignment in assignments.OrderByDescending(a => a.AssignedAtUtc))
        {
            response.Add(new MentorAssignmentDto
            {
                MentorAssignmentKey = assignment.MentorAssignmentKey,
                MentorUserKey = assignment.MentorUserKey,
                GroupKey = assignment.GroupKey,
                GroupName = groupNames.GetValueOrDefault(assignment.GroupKey, string.Empty),
                AssignedAtUtc = assignment.AssignedAtUtc,
                RevokedAtUtc = assignment.RevokedAtUtc,
                Member = memberLookup.GetValueOrDefault(assignment.MentorUserKey)
            });
        }

        return new ServiceResult<IEnumerable<MentorAssignmentDto>>(ResultType.Success, response);
    }
}

public sealed record GetKurinMentorCandidatesQuery(Guid KurinKey) : IRequest<ServiceResult<IEnumerable<MemberLookupDto>>>;

internal sealed class GetKurinMentorCandidatesQueryHandler : IRequestHandler<GetKurinMentorCandidatesQuery, ServiceResult<IEnumerable<MemberLookupDto>>>
{
    private readonly IUnitOfWork _uow;
    private readonly IBlobReadLinkService _links;

    public GetKurinMentorCandidatesQueryHandler(IUnitOfWork uow, IBlobReadLinkService links)
    {
        _uow = uow;
        _links = links;
    }

    public async Task<ServiceResult<IEnumerable<MemberLookupDto>>> Handle(GetKurinMentorCandidatesQuery request, CancellationToken cancellationToken)
    {
        var response = (await _uow.Memberships.GetMentorCandidatesAsync(request.KurinKey, cancellationToken))
            .Select(candidate => candidate.ToLookupDto())
            .ToList();
        return new ServiceResult<IEnumerable<MemberLookupDto>>(ResultType.Success, response.WithPhotoLinks(_links));
    }
}
