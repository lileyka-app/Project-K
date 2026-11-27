using FluentValidation;
using MediatR;
using ProjectK.BusinessLogic.Modules.DuesModule.Rules;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule.Requests;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Entry;

/// <summary>Rewrites an operation that nobody has verified yet. A verified one is locked (409).</summary>
public sealed record UpdateDuesEntryCommand(Guid GroupKey, Guid EntryKey, UpsertDuesEntryRequest Request)
    : IRequest<ServiceResult<Unit>>;

internal sealed class UpdateDuesEntryCommandValidator : AbstractValidator<UpdateDuesEntryCommand>
{
    public UpdateDuesEntryCommandValidator(TimeProvider time)
    {
        RuleFor(c => c.GroupKey).NotEmpty();
        RuleFor(c => c.EntryKey).NotEmpty();
        RuleFor(c => c.Request).NotNull().ChildRules(request => DuesEntryRules.Apply(request, time, DuesEntryRules.GroupKinds));
    }
}

internal sealed class UpdateDuesEntryCommandHandler : IRequestHandler<UpdateDuesEntryCommand, ServiceResult<Unit>>
{
    private readonly DuesAccessService _access;
    private readonly DuesEntryService _writer;
    private readonly IUnitOfWork _dues;
    private readonly ICurrentUserContext _currentUser;
    private readonly TimeProvider _time;

    public UpdateDuesEntryCommandHandler(
        DuesAccessService access,
        DuesEntryService writer,
        IUnitOfWork dues,
        ICurrentUserContext currentUser,
        TimeProvider time)
    {
        _access = access;
        _writer = writer;
        _dues = dues;
        _currentUser = currentUser;
        _time = time;
    }

    public async Task<ServiceResult<Unit>> Handle(UpdateDuesEntryCommand request, CancellationToken cancellationToken)
    {
        var (group, failure) = await _access.OpenGroupAsync<Unit>(request.GroupKey, cancellationToken);
        if (group is null)
        {
            return failure!;
        }

        var entry = await _dues.DuesEntries.GetByKeyAsync(request.EntryKey, cancellationToken);
        if (entry is null || entry.GroupKey != group.GroupKey || entry.IsDeleted)
        {
            return DuesErrors.NoEntry<Unit>();
        }

        if (DuesEntryLockRules.Check(entry) is { } locked)
        {
            return locked;
        }

        if (await _writer.CheckForGroupAsync<Unit>(group, request.Request, cancellationToken) is { } problem)
        {
            return problem;
        }

        DuesEntryService.Apply(entry, request.Request);
        DuesEntryHistoryRules.Record(entry, DuesEntryHistoryRules.Updated, _currentUser.UserId, _time.GetUtcNow().UtcDateTime);
        await _dues.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
