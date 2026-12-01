using FluentValidation;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Dtos.ScoreModule;
using ProjectK.Common.Exceptions;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Entry;

/// <summary>Changes what was given, not to whom: the target of an entry is what it is.</summary>
public sealed record UpdateScoreEntryCommand(Guid KurinKey, Guid EntryKey, UpsertScoreEntryRequest Request) : IRequest<ServiceResult<Unit>>;

internal sealed class UpdateScoreEntryCommandValidator : AbstractValidator<UpdateScoreEntryCommand>
{
    public UpdateScoreEntryCommandValidator(TimeProvider time)
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.EntryKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request => ScoreEntryRules.AddShapeRules(request, time));
    }
}

internal sealed class UpdateScoreEntryCommandHandler(
    ScoreAccessService access,
    KurinScoreService books,
    IUnitOfWork score,
    IAgendaModule agenda,
    ICurrentUserContext currentUser,
    TimeProvider time,
    IKraiModule profiles,
    ScoreHistoryService trail)
    : IRequestHandler<UpdateScoreEntryCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(UpdateScoreEntryCommand request, CancellationToken cancellationToken)
    {
        if (access.Refuse<Unit>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        var entry = await score.ScoreEntries.GetByKeyAsync(request.EntryKey, cancellationToken);
        if (entry is null || entry.KurinKey != request.KurinKey || entry.IsDeleted)
        {
            return ScoreErrors.NotFound<Unit>("There is no such entry here.");
        }

        if (entry.MembershipKey != request.Request.MembershipKey || entry.GroupKey != request.Request.GroupKey)
        {
            return ServiceResult<Unit>.Failure(ResultType.BadRequest, ScoreErrors.EntryTargetFixed, "An entry stays with whom it was given to; give a new one instead.");
        }

        var book = await books.OpenAsync(request.KurinKey, cancellationToken);
        if (await ScoreEntryRules.CheckAsync<Unit>(access, agenda, profiles, book, request.Request, entry.ScoreEntryKey, cancellationToken) is { } problem)
        {
            return problem;
        }

        var now = time.GetUtcNow().UtcDateTime;
        ScoreEntryRules.Apply(entry, request.Request, book);
        entry.UpdatedDate = now;
        score.ScoreEntries.Update(entry, cancellationToken);
        trail.Record(request.KurinKey, ScoreEntryRules.Entry, entry.ScoreEntryKey, ScoreEntryRules.Updated, ScoreEntryRules.Snapshot(entry), currentUser.UserId, now);

        try
        {
            await score.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRowException)
        {
            return ScoreEntryRules.GivenMeanwhile<Unit>();
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
