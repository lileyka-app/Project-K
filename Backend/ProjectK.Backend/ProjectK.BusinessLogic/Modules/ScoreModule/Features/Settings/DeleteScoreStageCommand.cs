using MediatR;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Settings;

/// <summary>A stage is only a slice: dropping it loses no points, so it goes for good.</summary>
public sealed record DeleteScoreStageCommand(Guid KurinKey, Guid ScoreStageKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteScoreStageCommandHandler : IRequestHandler<DeleteScoreStageCommand, ServiceResult<Unit>>
{
    private readonly ScorePermissionService _access;
    private readonly IUnitOfWork _score;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;
    private readonly ScoreHistoryService _trail;

    public DeleteScoreStageCommandHandler(ScorePermissionService access, IUnitOfWork score, ICurrentUserContext currentUser, TimeProvider time, ScoreHistoryService trail)
    {
        _access = access;
        _score = score;
        _currentUser = currentUser;
        _time = time;
        _trail = trail;
    }

    public async Task<ServiceResult<Unit>> Handle(DeleteScoreStageCommand request, CancellationToken cancellationToken)
    {
        if (await _access.RefuseSettingsAsync<Unit>(request.KurinKey, cancellationToken) is { } refused)
        {
            return refused;
        }

        var stage = await _score.ScoreStages.GetByKeyAsync(request.ScoreStageKey, cancellationToken);
        if (stage is null || stage.KurinKey != request.KurinKey)
        {
            return ScoreErrors.NotFound<Unit>("There is no such stage.");
        }

        var now = _time.GetUtcNow().UtcDateTime;
        _score.ScoreStages.Delete(stage, cancellationToken);
        _trail.Record(request.KurinKey, ScoreHistoryRules.Stage, stage.ScoreStageKey, ScoreHistoryRules.Deleted,
            new { stage.Name, stage.FromDate, stage.ToDate }, _currentUser.UserId, now);

        await _score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
