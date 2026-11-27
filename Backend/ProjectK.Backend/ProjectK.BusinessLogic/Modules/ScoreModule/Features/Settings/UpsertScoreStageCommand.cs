using FluentValidation;
using MediatR;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ScoreModule.Requests;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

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

internal sealed class UpsertScoreStageCommandHandler : IRequestHandler<UpsertScoreStageCommand, ServiceResult<Guid>>
{
    private readonly ScoreAccessService _access;
    private readonly IUnitOfWork _score;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;
    private readonly ScoreHistoryService _trail;

    public UpsertScoreStageCommandHandler(ScoreAccessService access, IUnitOfWork score, ICurrentUserContext currentUser, TimeProvider time, ScoreHistoryService trail)
    {
        _access = access;
        _score = score;
        _currentUser = currentUser;
        _time = time;
        _trail = trail;
    }

    public async Task<ServiceResult<Guid>> Handle(UpsertScoreStageCommand request, CancellationToken cancellationToken)
    {
        if (await _access.RefuseSettingsAsync<Guid>(request.KurinKey, cancellationToken) is { } refused)
        {
            return refused;
        }

        var now = _time.GetUtcNow().UtcDateTime;
        ScoreStage stage;
        if (request.ScoreStageKey is { } key)
        {
            var found = await _score.ScoreStages.GetByKeyAsync(key, cancellationToken);
            if (found is null || found.KurinKey != request.KurinKey)
            {
                return ScoreErrors.NotFound<Guid>("There is no such stage.");
            }

            stage = found;
        }
        else
        {
            stage = new ScoreStage { KurinKey = request.KurinKey, CreatedDate = now };
            _score.ScoreStages.Create(stage, cancellationToken);
        }

        stage.Name = request.Request.Name.Trim();
        stage.FromDate = request.Request.FromDate;
        stage.ToDate = request.Request.ToDate;
        stage.UpdatedDate = now;
        _trail.Record(request.KurinKey, ScoreHistoryRules.Stage, stage.ScoreStageKey, request.ScoreStageKey is null ? ScoreHistoryRules.Created : ScoreHistoryRules.Updated,
            new { stage.Name, stage.FromDate, stage.ToDate }, _currentUser.UserId, now);

        await _score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Guid>(request.ScoreStageKey is null ? ResultType.Created : ResultType.Success, stage.ScoreStageKey);
    }
}
