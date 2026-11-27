using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Registry;

public sealed class GetMembersQuery : IRequest<ServiceResult<IEnumerable<MemberDto>>>
{
    public Guid GroupKey { get; set; }
    public Guid KurinKey { get; set; }
    public GetMembersQuery(Guid groupKey, Guid kurinKey)
    {
        GroupKey = groupKey;
        KurinKey = kurinKey;
    }
}

internal sealed class GetMembersQueryHandler : IRequestHandler<GetMembersQuery, ServiceResult<IEnumerable<MemberDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBlobReadLinkService _links;
    private readonly IMemberFieldAccess _fieldAccess;
    private readonly IKurinTagVisibilityService _tagVisibility;

    public GetMembersQueryHandler(
        IUnitOfWork unitOfWork,
        IBlobReadLinkService links,
        IMemberFieldAccess fieldAccess,
        IKurinTagVisibilityService tagVisibility)
    {
        _unitOfWork = unitOfWork;
        _links = links;
        _fieldAccess = fieldAccess;
        _tagVisibility = tagVisibility;
    }

    public async Task<ServiceResult<IEnumerable<MemberDto>>> Handle(GetMembersQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<MemberListRowModel> rows;
        if (request.KurinKey == Guid.Empty)
        {
            rows = await _unitOfWork.Memberships.GetRosterRowsByGroupAsync(request.GroupKey, cancellationToken);
        }
        else if (request.GroupKey == Guid.Empty)
        {
            rows = await _unitOfWork.Memberships.GetRosterRowsByKurinAsync(request.KurinKey, cancellationToken);
        }
        else
        {
            return ServiceResult<IEnumerable<MemberDto>>.Failure(ResultType.BadRequest, KurinErrors.RosterScopeRequired, "A roster is read for a group or for a kurin, not both.");
        }

        // Read whole and masked here, row by row: the registry export reads through this query too,
        // so whatever a viewer may not see never reaches a sheet either.
        var mask = await _fieldAccess.ForViewerAsync(cancellationToken);
        var response = new List<MemberDto>(rows.Count);
        foreach (var row in rows)
        {
            var member = row.ToDto(_links);
            mask.Apply(member, member.UserKey, row.GroupKey);
            response.Add(member);
        }

        await _tagVisibility.FillAsync(request.KurinKey, response, cancellationToken);
        return new ServiceResult<IEnumerable<MemberDto>>(ResultType.Success, response);
    }
}
