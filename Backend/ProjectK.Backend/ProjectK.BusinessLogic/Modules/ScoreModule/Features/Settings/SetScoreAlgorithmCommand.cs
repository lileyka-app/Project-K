using FluentValidation;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Settings;

public sealed record SetScoreAlgorithmCommand(Guid KurinKey, SetScoreAlgorithmRequest Request) : IRequest<ServiceResult<Unit>>;

internal sealed class SetScoreAlgorithmCommandValidator : AbstractValidator<SetScoreAlgorithmCommand>
{
    public SetScoreAlgorithmCommandValidator()
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.Request.Algorithm).IsInEnum();
    }
}

internal sealed class SetScoreAlgorithmCommandHandler(
    ScoreAccessService access,
    IUnitOfWork score,
    ICurrentUserContext currentUser,
    TimeProvider time,
    ScoreHistoryService trail)
    : IRequestHandler<SetScoreAlgorithmCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(SetScoreAlgorithmCommand request, CancellationToken cancellationToken)
    {
        if (await access.RefuseSettingsAsync<Unit>(request.KurinKey, cancellationToken) is { } refused)
        {
            return refused;
        }

        var now = time.GetUtcNow().UtcDateTime;
        var settings = await score.KurinScoreSettings.GetForKurinAsync(request.KurinKey, cancellationToken);
        if (settings is null)
        {
            settings = new KurinScoreSettings { KurinKey = request.KurinKey, CreatedDate = now };
            score.KurinScoreSettings.Create(settings, cancellationToken);
        }

        settings.Algorithm = request.Request.Algorithm;
        settings.SetByUserKey = currentUser.UserId;
        settings.UpdatedDate = now;
        trail.Record(request.KurinKey, ScoreEntryRules.Settings, settings.KurinScoreSettingsKey, ScoreEntryRules.Updated, new { settings.Algorithm }, currentUser.UserId, now);

        await score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
