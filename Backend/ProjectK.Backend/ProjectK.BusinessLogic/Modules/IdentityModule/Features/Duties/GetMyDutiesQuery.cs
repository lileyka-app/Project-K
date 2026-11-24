using MediatR;
using ProjectK.BusinessLogic.Modules.IdentityModule.Rules;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Duties;

/// <summary>
/// What waits on the person as провід, in every kurin where they hold an office, asked of each module
/// that gives the провід things to do: вмілості to confirm, money to acknowledge or verify, past events
/// nobody marked attendance at. The viewer arrives with the kurin, the agenda's view of the person
/// there and their rights there already worked out, so a module never reads the person's offices
/// again, and answers only what those rights let the person act on: the list never names a thing the
/// page behind it would refuse. What the person hid stays out while it has not grown, and is counted
/// instead.
/// </summary>
public sealed record GetMyDutiesQuery : IRequest<ServiceResult<MyDutiesDto>>;

internal sealed class GetMyDutiesQueryHandler : IRequestHandler<GetMyDutiesQuery, ServiceResult<MyDutiesDto>>
{
    private readonly IAgendaModule _viewers;
    private readonly IDuesModule _dues;
    private readonly IScoreModule _score;
    private readonly IKurinModule _kurins;
    private readonly IProbesAndBadgesModule _progress;
    private readonly IPermissionService _permissions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserContext _currentUser;

    public GetMyDutiesQueryHandler(
        IAgendaModule viewers,
        IDuesModule dues,
        IScoreModule score,
        IKurinModule kurins,
        IProbesAndBadgesModule progress,
        IPermissionService permissions,
        IUnitOfWork unitOfWork,
        ICurrentUserContext currentUser)
    {
        _viewers = viewers;
        _dues = dues;
        _score = score;
        _kurins = kurins;
        _progress = progress;
        _permissions = permissions;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<ServiceResult<MyDutiesDto>> Handle(GetMyDutiesQuery request, CancellationToken cancellationToken)
    {
        var duties = new List<MyDutyDto>();

        foreach (var context in await _viewers.GetForCurrentAccountAsync(cancellationToken))
        {
            if (context.Roles.Count == 0)
            {
                continue;
            }

            var kurinKey = context.Membership.KurinKey;
            var permissions = await _permissions.ResolveAsync(context.Roles, kurinKey, cancellationToken);
            var viewer = new DutyViewerModel(kurinKey, context.Viewer, new DutyRightsModel(permissions, context.LedGroupKeys));
            var kurin = MyKurinRefDto.Of(context.Membership, _currentUser.KurinKey);

            var found = new List<PendingDutyModel>();
            found.AddRange(await _dues.GetDutiesAsync(viewer, cancellationToken));
            found.AddRange(await _score.GetDutiesAsync(viewer, cancellationToken));
            found.AddRange(await _kurins.GetDutiesAsync(viewer, cancellationToken));
            found.AddRange(await _progress.GetDutiesAsync(viewer, cancellationToken));

            // By kind, not by the order the modules are asked in; OrderBy is stable, so a module's own order stays.
            duties.AddRange(found.OrderBy(duty => duty.Kind).Select(duty => ToDto(duty, kurin)));
        }

        var dismissed = _currentUser.UserId is { } userKey && duties.Count > 0
            ? (await _unitOfWork.DismissedDuties.GetForUserAsync(userKey, cancellationToken)).ToDictionary(d => d.DutyKey, StringComparer.Ordinal)
            : new Dictionary<string, DismissedDuty>(StringComparer.Ordinal);
        bool Hidden(MyDutyDto duty) => dismissed.TryGetValue(duty.Key, out var dismissal) && DutyDismissalRules.StillHidden(duty, dismissal);

        return new ServiceResult<MyDutiesDto>(ResultType.Success, new MyDutiesDto
        {
            Items = duties.Where(duty => !Hidden(duty)).ToList(),
            HiddenCount = duties.Count(Hidden)
        });
    }

    private static MyDutyDto ToDto(PendingDutyModel duty, MyKurinRefDto kurin)
    {
        var dto = new MyDutyDto
        {
            Kind = duty.Kind,
            Kurin = kurin,
            Count = duty.Count,
            GroupKey = duty.GroupKey,
            GroupName = duty.GroupName,
            AgendaItemKey = duty.AgendaItemKey,
            OccurrenceStartUtc = duty.OccurrenceStartUtc,
            Title = duty.Title,
            MemberKey = duty.MemberKey
        };
        return dto with { Key = DutyDismissalRules.KeyOf(dto), Fingerprint = DutyDismissalRules.FingerprintOf(dto) };
    }
}
