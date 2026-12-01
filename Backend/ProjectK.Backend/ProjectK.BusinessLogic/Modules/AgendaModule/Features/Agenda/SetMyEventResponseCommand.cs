using FluentValidation;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;

/// <summary>
/// The person's answer to one occurrence of an event of any of their kurins, from the dashboard.
/// Refused on an event they could not see from that kurin's calendar — the one visibility rule for
/// both. <paramref name="OccurrenceStartUtc"/> is null for a one-off event.
/// </summary>
public sealed record SetMyEventResponseCommand(Guid AgendaItemKey, DateTime? OccurrenceStartUtc, AgendaResponseStatus Status) : IRequest<ServiceResult<Unit>>;

internal sealed class SetMyEventResponseCommandValidator : AbstractValidator<SetMyEventResponseCommand>
{
    public SetMyEventResponseCommandValidator()
    {
        RuleFor(c => c.AgendaItemKey).NotEmpty();
        RuleFor(c => c.Status).IsInEnum();
    }
}

internal sealed class SetMyEventResponseCommandHandler(
    AgendaViewerService scopes,
    IUnitOfWork unitOfWork,
    TimeProvider time,
    IAgendaResponseService rsvps)
    : IRequestHandler<SetMyEventResponseCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(SetMyEventResponseCommand request, CancellationToken cancellationToken)
    {
        var viewers = (await scopes.GetForCurrentAccountAsync(cancellationToken)).Select(context => context.Viewer).ToList();
        var outcome = await rsvps.AnswerAsync(
            viewers, request.AgendaItemKey, request.OccurrenceStartUtc, request.Status, time.GetUtcNow().UtcDateTime, cancellationToken);

        switch (outcome)
        {
            case AgendaResponseOutcome.NoSuchEvent:
                return ServiceResult<Unit>.Failure(ResultType.NotFound, AgendaErrors.AgendaNotFound, "There is no such event.");
            case AgendaResponseOutcome.NotVisible:
                return ServiceResult<Unit>.Failure(ResultType.Forbidden, AgendaErrors.AgendaNotVisible, "You cannot respond to this event.");
            case AgendaResponseOutcome.NoSuchOccurrence:
                return ServiceResult<Unit>.Failure(ResultType.BadRequest, AgendaErrors.AgendaNotOccurrence, "The event has no occurrence starting at that time.");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
