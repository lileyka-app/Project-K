using FluentValidation;
using MediatR;
using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ScoreModule.Requests;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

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

internal sealed class CreateKvBookEntryCommandHandler : IRequestHandler<CreateKvBookEntryCommand, ServiceResult<Guid>>
{
    private readonly ScoreAccessService _access;
    private readonly KurinScoreService _books;
    private readonly IUnitOfWork _score;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;
    private readonly ScoreHistoryService _trail;

    public CreateKvBookEntryCommandHandler(ScoreAccessService access, KurinScoreService books, IUnitOfWork score, ICurrentUserContext currentUser, TimeProvider time, ScoreHistoryService trail)
    {
        _access = access;
        _books = books;
        _score = score;
        _currentUser = currentUser;
        _time = time;
        _trail = trail;
    }

    public async Task<ServiceResult<Guid>> Handle(CreateKvBookEntryCommand request, CancellationToken cancellationToken)
    {
        if (await _access.RefusePrivateAsync<Guid>(request.KurinKey, ResourceAction.Create, cancellationToken) is { } refused)
        {
            return refused;
        }

        var book = await _books.OpenAsync(request.KurinKey, cancellationToken);
        if (await KvBookEntryRules.CheckAsync<Guid>(_score, book, request.Request, cancellationToken) is { } problem)
        {
            return problem;
        }

        var now = _time.GetUtcNow().UtcDateTime;
        var entry = new KvBookEntry { KurinKey = request.KurinKey, MembershipKey = request.Request.MembershipKey, CreatedByUserKey = _currentUser.UserId, CreatedDate = now, UpdatedDate = now };
        KvBookEntryRules.Apply(entry, request.Request);
        _score.KvBookEntries.Create(entry, cancellationToken);
        _trail.Record(request.KurinKey, ScoreHistoryRules.PrivateEntry, entry.PrivateScoreEntryKey, ScoreHistoryRules.Created, KvBookEntryRules.Snapshot(entry), _currentUser.UserId, now);

        await _score.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Guid>(ResultType.Created, entry.PrivateScoreEntryKey);
    }
}
