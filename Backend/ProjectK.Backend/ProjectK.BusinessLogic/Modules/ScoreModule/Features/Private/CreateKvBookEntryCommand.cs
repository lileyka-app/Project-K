using FluentValidation;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Private;

public sealed record CreateKvBookEntryCommand(Guid KurinKey, UpsertKvBookEntryRequest Request) : IRequest<ServiceResult<Guid>>;

internal sealed class CreateKvBookEntryCommandValidator : AbstractValidator<CreateKvBookEntryCommand>
{
    public CreateKvBookEntryCommandValidator(TimeProvider time)
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request => KvBookEntryRules.AddShapeRules(request, time));
    }
}

internal sealed class CreateKvBookEntryCommandHandler(
    ScoreAccessService access,
    KurinScoreService books,
    IUnitOfWork score,
    ICurrentUserContext currentUser,
    TimeProvider time,
    ScoreHistoryService trail)
    : IRequestHandler<CreateKvBookEntryCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(CreateKvBookEntryCommand request, CancellationToken cancellationToken)
    {
        if (await access.RefusePrivateAsync<Guid>(request.KurinKey, ResourceAction.Create, cancellationToken) is { } refused)
        {
            return refused;
        }

        var book = await books.OpenAsync(request.KurinKey, cancellationToken);
        if (await KvBookEntryRules.CheckAsync<Guid>(score, book, request.Request, cancellationToken) is { } problem)
        {
            return problem;
        }

        var now = time.GetUtcNow().UtcDateTime;
        var entry = new KvBookEntry { KurinKey = request.KurinKey, MembershipKey = request.Request.MembershipKey, CreatedByUserKey = currentUser.UserId, CreatedDate = now, UpdatedDate = now };
        KvBookEntryRules.Apply(entry, request.Request);
        score.KvBookEntries.Create(entry, cancellationToken);
        trail.Record(request.KurinKey, ScoreEntryRules.PrivateEntry, entry.PrivateScoreEntryKey, ScoreEntryRules.Created, KvBookEntryRules.Snapshot(entry), currentUser.UserId, now);

        await score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Guid>(ResultType.Created, entry.PrivateScoreEntryKey);
    }
}
