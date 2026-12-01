using FluentValidation;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Settings;

/// <summary>A new position on the list, or a change to one. A change does not touch what was already given by it.</summary>
public sealed record UpsertScoreItemCommand(Guid KurinKey, Guid? ScoreItemKey, UpsertScoreItemRequest Request) : IRequest<ServiceResult<Guid>>;

internal sealed class UpsertScoreItemCommandValidator : AbstractValidator<UpsertScoreItemCommand>
{
    public UpsertScoreItemCommandValidator()
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request =>
        {
            request.RuleFor(r => r.Name).NotEmpty().MaximumLength(100);
            request.RuleFor(r => r.Points).NotEqual(0).InclusiveBetween(-1000, 1000);
        });
    }
}

internal sealed class UpsertScoreItemCommandHandler(
    ScoreAccessService access,
    IUnitOfWork score,
    ICurrentUserContext currentUser,
    TimeProvider time,
    ScoreHistoryService trail)
    : IRequestHandler<UpsertScoreItemCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(UpsertScoreItemCommand request, CancellationToken cancellationToken)
    {
        if (await access.RefuseSettingsAsync<Guid>(request.KurinKey, cancellationToken) is { } refused)
        {
            return refused;
        }

        var now = time.GetUtcNow().UtcDateTime;
        ScoreItem item;
        if (request.ScoreItemKey is { } key)
        {
            var found = await score.ScoreItems.GetByKeyAsync(key, cancellationToken);
            if (found is null || found.KurinKey != request.KurinKey)
            {
                return ScoreErrors.NotFound<Guid>("There is no such position on the list.");
            }

            item = found;
        }
        else
        {
            item = new ScoreItem { KurinKey = request.KurinKey, CreatedDate = now };
            score.ScoreItems.Create(item, cancellationToken);
        }

        item.Name = request.Request.Name.Trim();
        item.Points = request.Request.Points;
        item.IsArchived = request.Request.IsArchived;
        item.UpdatedDate = now;
        trail.Record(request.KurinKey, ScoreEntryRules.Item, item.ScoreItemKey, request.ScoreItemKey is null ? ScoreEntryRules.Created : ScoreEntryRules.Updated,
            new { item.Name, item.Points, item.IsArchived }, currentUser.UserId, now);

        await score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Guid>(request.ScoreItemKey is null ? ResultType.Created : ResultType.Success, item.ScoreItemKey);
    }
}
