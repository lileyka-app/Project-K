using FluentValidation;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Settings;

public sealed record UpsertScoreStageCommand(Guid KurinKey, Guid? ScoreStageKey, UpsertScoreStageRequest Request) : IRequest<ServiceResult<Guid>>;

internal sealed class UpsertScoreStageCommandValidator : AbstractValidator<UpsertScoreStageCommand>
{
    public UpsertScoreStageCommandValidator()
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request =>
        {
            request.RuleFor(r => r.Name).NotEmpty().MaximumLength(100);
            request.RuleFor(r => r.ToDate).GreaterThanOrEqualTo(r => r.FromDate).WithMessage("A stage ends no earlier than it starts.");
        });
    }
}

internal sealed class UpsertScoreStageCommandHandler(
    ScoreAccessService access,
    IUnitOfWork score,
    ICurrentUserContext currentUser,
    TimeProvider time,
    ScoreHistoryService trail)
    : IRequestHandler<UpsertScoreStageCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(UpsertScoreStageCommand request, CancellationToken cancellationToken)
    {
        if (await access.RefuseSettingsAsync<Guid>(request.KurinKey, cancellationToken) is { } refused)
        {
            return refused;
        }

        var now = time.GetUtcNow().UtcDateTime;
        ScoreStage stage;
        if (request.ScoreStageKey is { } key)
        {
            var found = await score.ScoreStages.GetByKeyAsync(key, cancellationToken);
            if (found is null || found.KurinKey != request.KurinKey)
            {
                return ScoreErrors.NotFound<Guid>("There is no such stage.");
            }

            stage = found;
        }
        else
        {
            stage = new ScoreStage { KurinKey = request.KurinKey, CreatedDate = now };
            score.ScoreStages.Create(stage, cancellationToken);
        }

        stage.Name = request.Request.Name.Trim();
        stage.FromDate = request.Request.FromDate;
        stage.ToDate = request.Request.ToDate;
        stage.UpdatedDate = now;
        trail.Record(request.KurinKey, ScoreEntryRules.Stage, stage.ScoreStageKey, request.ScoreStageKey is null ? ScoreEntryRules.Created : ScoreEntryRules.Updated,
            new { stage.Name, stage.FromDate, stage.ToDate }, currentUser.UserId, now);

        await score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Guid>(request.ScoreStageKey is null ? ResultType.Created : ResultType.Success, stage.ScoreStageKey);
    }
}
