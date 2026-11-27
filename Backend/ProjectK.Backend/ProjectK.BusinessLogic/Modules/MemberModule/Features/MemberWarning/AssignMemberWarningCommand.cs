using MediatR;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Events.MemberModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.MemberWarning;

public sealed class AssignMemberWarningCommand : IRequest<ServiceResult<MemberWarningDto>>
{
    public AssignMemberWarningCommand(Guid memberKey, MemberWarningLevel level)
    {
        MemberKey = memberKey;
        Level = level;
    }

    public Guid MemberKey { get; }
    public MemberWarningLevel Level { get; }
}

internal sealed class AssignMemberWarningCommandHandler : IRequestHandler<AssignMemberWarningCommand, ServiceResult<MemberWarningDto>>
{
    private static readonly IReadOnlyDictionary<MemberWarningLevel, int> LevelDurationsInMonths =
        new Dictionary<MemberWarningLevel, int>
        {
            [MemberWarningLevel.Level1] = 3,
            [MemberWarningLevel.Level2] = 6,
            [MemberWarningLevel.Level3] = 12
        };

    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IDomainEventPublisher _events;
    private readonly IResourceAccessService _access;
    private readonly IJournalModule _audit;

    public AssignMemberWarningCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserContext currentUserContext,
        IDomainEventPublisher events,
        IResourceAccessService access,
        IJournalModule audit)
    {
        _unitOfWork = unitOfWork;
        _currentUserContext = currentUserContext;
        _events = events;
        _access = access;
        _audit = audit;
    }

    public async Task<ServiceResult<MemberWarningDto>> Handle(AssignMemberWarningCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(typeof(MemberWarningLevel), request.Level))
        {
            return ServiceResult<MemberWarningDto>.Failure(ResultType.BadRequest, MemberErrors.InvalidWarningLevel, "No such warning level.");
        }

        if (!_currentUserContext.UserId.HasValue)
        {
            return ServiceResult<MemberWarningDto>.Failure(ResultType.Unauthorized, MemberErrors.Unauthorized, "The access token carries no readable user identity.");
        }

        var member = await _unitOfWork.Members.GetByKeyAsync(request.MemberKey, cancellationToken);
        if (member is null)
        {
            return ServiceResult<MemberWarningDto>.Failure(ResultType.NotFound, MemberErrors.MemberNotFound, "No such member.");
        }

        // The permission at the endpoint covers every level; which levels this person may give is
        // the kurin's policy.
        var level = await _access.CheckCapabilityAsync(
            KurinCapabilityRules.GiveWarning(request.Level), ResourceType.Member, request.MemberKey, cancellationToken);
        if (!level.IsAllowed)
        {
            return ServiceResult<MemberWarningDto>.Failure(
                ResultType.Forbidden,
                MemberErrors.WarningLevelNotAllowed,
                "The kurin's policy does not let you give a warning of this level.");
        }

        var now = DateTime.UtcNow;
        var activeWarnings = await _unitOfWork.MemberWarnings
            .GetActiveByMemberKeyAsync(request.MemberKey, now, cancellationToken);

        var activeLevels = activeWarnings.Select(w => w.Level).ToHashSet();

        if (!CanAssignLevel(request.Level, activeLevels))
        {
            return ServiceResult<MemberWarningDto>.Failure(ResultType.Conflict, MemberErrors.WarningLevelOutOfOrder, "This level does not follow the warnings in force.");
        }

        var expiresAtUtc = now.AddMonths(LevelDurationsInMonths[request.Level]);

        var warningEntity = new Common.Entities.MemberModule.MemberWarning
        {
            MemberKey = request.MemberKey,
            KurinKey = _currentUserContext.KurinKey ?? Guid.Empty,
            Level = request.Level,
            IssuedAtUtc = now,
            ExpiresAtUtc = expiresAtUtc,
            IssuedByUserKey = _currentUserContext.UserId.Value,
            UpdatedDate = now
        };

        _unitOfWork.MemberWarnings.Create(warningEntity, cancellationToken);

        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Warning,
                JournalActionRules.Warning.Given,
                warningEntity.MemberWarningKey,
                KurinReportRules.WarningLevel(warningEntity.Level),
                warningEntity.MemberKey,
                JournalChangeRules.Added(
                    ("level", warningEntity.Level),
                    ("expiresAtUtc", warningEntity.ExpiresAtUtc))),
            cancellationToken);

        var changes = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (changes <= 0)
        {
            return ServiceResult<MemberWarningDto>.Failure(ResultType.InternalServerError, MemberErrors.MemberNotSaved, "The warning could not be saved.");
        }

        await NotifyMemberOwnerAsync(member, warningEntity, cancellationToken);

        var response = warningEntity.ToDto();
        return new ServiceResult<MemberWarningDto>(ResultType.Created, response);
    }

    private static bool CanAssignLevel(MemberWarningLevel requestedLevel, IReadOnlySet<MemberWarningLevel> activeLevels)
    {
        return requestedLevel switch
        {
            MemberWarningLevel.Level1 => !activeLevels.Contains(MemberWarningLevel.Level1),
            MemberWarningLevel.Level2 => activeLevels.Contains(MemberWarningLevel.Level1) && !activeLevels.Contains(MemberWarningLevel.Level2),
            MemberWarningLevel.Level3 => activeLevels.Contains(MemberWarningLevel.Level2) && !activeLevels.Contains(MemberWarningLevel.Level3),
            _ => false
        };
    }

    private async Task NotifyMemberOwnerAsync(
        Common.Entities.MemberModule.Member member,
        Common.Entities.MemberModule.MemberWarning warning,
        CancellationToken cancellationToken)
    {
        if (!member.UserKey.HasValue)
        {
            return;
        }

        await _events.PublishAsync(
            new MemberWarningAssigned(
                warning.MemberWarningKey,
                member.MemberKey,
                member.UserKey.Value,
                warning.Level,
                _currentUserContext.UserId),
            cancellationToken);
    }
}
