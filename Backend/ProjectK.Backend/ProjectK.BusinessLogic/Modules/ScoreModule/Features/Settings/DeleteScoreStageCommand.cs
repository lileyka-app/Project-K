using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Settings;

/// <summary>A stage is only a slice: dropping it loses no points, so it goes for good.</summary>
public sealed record DeleteScoreStageCommand(Guid KurinKey, Guid ScoreStageKey) : IRequest<ServiceResult<Unit>>;

internal sealed class DeleteScoreStageCommandHandler(
    ScoreAccessService access,
    IUnitOfWork score,
    ICurrentUserContext currentUser,
    TimeProvider time,
    ScoreHistoryService trail)
    : IRequestHandler<DeleteScoreStageCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DeleteScoreStageCommand request, CancellationToken cancellationToken)
    {
        if (await access.RefuseSettingsAsync<Unit>(request.KurinKey, cancellationToken) is { } refused)
        {
            return refused;
        }

        var stage = await score.ScoreStages.GetByKeyAsync(request.ScoreStageKey, cancellationToken);
        if (stage is null || stage.KurinKey != request.KurinKey)
        {
            return ScoreErrors.NotFound<Unit>("There is no such stage.");
        }

        var now = time.GetUtcNow().UtcDateTime;
        score.ScoreStages.Delete(stage, cancellationToken);
        trail.Record(request.KurinKey, ScoreEntryRules.Stage, stage.ScoreStageKey, ScoreEntryRules.Deleted,
            new { stage.Name, stage.FromDate, stage.ToDate }, currentUser.UserId, now);

        await score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
