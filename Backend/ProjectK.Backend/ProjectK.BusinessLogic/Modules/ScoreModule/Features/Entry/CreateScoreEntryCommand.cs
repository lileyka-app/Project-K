using FluentValidation;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Exceptions;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Entry;

public sealed record CreateScoreEntryCommand(Guid KurinKey, UpsertScoreEntryRequest Request) : IRequest<ServiceResult<Guid>>;

internal sealed class CreateScoreEntryCommandValidator : AbstractValidator<CreateScoreEntryCommand>
{
    public CreateScoreEntryCommandValidator(TimeProvider time)
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request => ScoreEntryRules.AddShapeRules(request, time));
    }
}

internal sealed class CreateScoreEntryCommandHandler(
    ScoreAccessService access,
    KurinScoreService books,
    IUnitOfWork score,
    IAgendaModule agenda,
    ICurrentUserContext currentUser,
    TimeProvider time,
    IKraiModule profiles,
    ScoreHistoryService trail)
    : IRequestHandler<CreateScoreEntryCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(CreateScoreEntryCommand request, CancellationToken cancellationToken)
    {
        if (access.Refuse<Guid>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        var book = await books.OpenAsync(request.KurinKey, cancellationToken);
        if (await ScoreEntryRules.CheckAsync<Guid>(access, agenda, profiles, book, request.Request, null, cancellationToken) is { } problem)
        {
            return problem;
        }

        var now = time.GetUtcNow().UtcDateTime;
        var entry = new ScoreEntry
        {
            KurinKey = request.KurinKey,
            MembershipKey = request.Request.MembershipKey,
            GroupKey = request.Request.GroupKey,
            CreatedByUserKey = currentUser.UserId,
            CreatedDate = now,
            UpdatedDate = now
        };
        ScoreEntryRules.Apply(entry, request.Request, book);
        score.ScoreEntries.Create(entry, cancellationToken);
        trail.Record(request.KurinKey, ScoreEntryRules.Entry, entry.ScoreEntryKey, ScoreEntryRules.Created, ScoreEntryRules.Snapshot(entry), currentUser.UserId, now);

        try
        {
            await score.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRowException)
        {
            return ScoreEntryRules.GivenMeanwhile<Guid>();
        }

        return new ServiceResult<Guid>(ResultType.Created, entry.ScoreEntryKey);
    }
}
