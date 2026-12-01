using ProjectK.BusinessLogic.Modules.KurinModule.Features.Leadership;
using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Models.MemberModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.MentorAssignment;

public sealed record GetGroupMentorsQuery(Guid GroupKey) : IRequest<ServiceResult<IEnumerable<MemberLookupDto>>>;

internal sealed class GetGroupMentorsQueryHandler(
    IUnitOfWork unitOfWork,
    IMemberModule members,
    IBlobReadLinkService links)
    : IRequestHandler<GetGroupMentorsQuery, ServiceResult<IEnumerable<MemberLookupDto>>>
{
    public async Task<ServiceResult<IEnumerable<MemberLookupDto>>> Handle(GetGroupMentorsQuery request, CancellationToken cancellationToken)
    {
        var assignments = await unitOfWork.MentorAssignments.GetByGroupKeyAsync(request.GroupKey, cancellationToken);
        var activeAssignments = assignments.Where(a => a.RevokedAtUtc == null).ToList();

        var mentorMembers = new List<MemberSummaryModel>();
        foreach (var assignment in activeAssignments)
        {
            var member = await members.FindByAccountAsync(assignment.MentorUserKey, cancellationToken);
            if (member != null)
            {
                mentorMembers.Add(member);
            }
        }

        var uniqueMentors = mentorMembers
            .GroupBy(m => m.MemberKey)
            .Select(g => g.First())
            .ToList();

        var response = uniqueMentors.Select(mentor => mentor.ToLookupDto(links)).ToList();
        return new ServiceResult<IEnumerable<MemberLookupDto>>(ResultType.Success, response);
    }
}

public sealed record GetKurinMentorAssignmentsQuery(Guid KurinKey) : IRequest<ServiceResult<IEnumerable<MentorAssignmentDto>>>;

internal sealed class GetKurinMentorAssignmentsQueryHandler(
    IUnitOfWork unitOfWork,
    IMembershipService memberships,
    IBlobReadLinkService links,
    IKurinService kurins)
    : IRequestHandler<GetKurinMentorAssignmentsQuery, ServiceResult<IEnumerable<MentorAssignmentDto>>>
{
    public async Task<ServiceResult<IEnumerable<MentorAssignmentDto>>> Handle(GetKurinMentorAssignmentsQuery request, CancellationToken cancellationToken)
    {
        var assignments = await unitOfWork.MentorAssignments.GetByKurinKeyAsync(request.KurinKey, cancellationToken);
        var memberLookup = (await memberships.GetLookupByKurinAsync(request.KurinKey, cancellationToken))
            .WithPhotoLinks(links)
            .Where(member => member.UserKey.HasValue)
            .ToDictionary(member => member.UserKey!.Value);
        var groupNames = await kurins.GetGroupNamesAsync(request.KurinKey, cancellationToken);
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

internal sealed class GetKurinMentorCandidatesQueryHandler(
    IUnitOfWork uow,
    IBlobReadLinkService links)
    : IRequestHandler<GetKurinMentorCandidatesQuery, ServiceResult<IEnumerable<MemberLookupDto>>>
{
    public async Task<ServiceResult<IEnumerable<MemberLookupDto>>> Handle(GetKurinMentorCandidatesQuery request, CancellationToken cancellationToken)
    {
        var response = (await uow.Memberships.GetMentorCandidatesAsync(request.KurinKey, cancellationToken))
            .Select(candidate => candidate.ToLookupDto())
            .ToList();
        return new ServiceResult<IEnumerable<MemberLookupDto>>(ResultType.Success, response.WithPhotoLinks(links));
    }
}
