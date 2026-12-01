using FluentValidation;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Private;

public sealed record UpdateKvBookEntryCommand(Guid KurinKey, Guid EntryKey, UpsertKvBookEntryRequest Request) : IRequest<ServiceResult<Unit>>;

internal sealed class UpdateKvBookEntryCommandValidator : AbstractValidator<UpdateKvBookEntryCommand>
{
    public UpdateKvBookEntryCommandValidator(TimeProvider time)
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.EntryKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request => KvBookEntryRules.AddShapeRules(request, time));
    }
}

internal sealed class UpdateKvBookEntryCommandHandler(
    ScoreAccessService access,
    KurinScoreService books,
    IUnitOfWork score,
    ICurrentUserContext currentUser,
    TimeProvider time,
    ScoreHistoryService trail)
    : IRequestHandler<UpdateKvBookEntryCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(UpdateKvBookEntryCommand request, CancellationToken cancellationToken)
    {
        if (await access.RefusePrivateAsync<Unit>(request.KurinKey, ResourceAction.Update, cancellationToken) is { } refused)
        {
            return refused;
        }

        var entry = await score.KvBookEntries.GetByKeyAsync(request.EntryKey, cancellationToken);
        if (entry is null || entry.KurinKey != request.KurinKey || entry.IsDeleted)
        {
            return ScoreErrors.NotFound<Unit>("There is no such entry here.");
        }

        if (entry.MembershipKey != request.Request.MembershipKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, ScoreErrors.EntryTargetFixed, "An entry stays with whom it was written about; write a new one instead.");
        }

        var book = await books.OpenAsync(request.KurinKey, cancellationToken);
        if (await KvBookEntryRules.CheckAsync<Unit>(score, book, request.Request, cancellationToken) is { } problem)
        {
            return problem;
        }

        var now = time.GetUtcNow().UtcDateTime;
        KvBookEntryRules.Apply(entry, request.Request);
        entry.UpdatedDate = now;
        score.KvBookEntries.Update(entry, cancellationToken);
        trail.Record(request.KurinKey, ScoreEntryRules.PrivateEntry, entry.PrivateScoreEntryKey, ScoreEntryRules.Updated, KvBookEntryRules.Snapshot(entry), currentUser.UserId, now);

        await score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
