using ProjectK.BusinessLogic.Modules.ScoreModule.Models;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Exceptions;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Features.Sheet;

/// <summary>
/// Says one occurrence of an event did not take place — or takes that back. It drops the occurrence
/// from the провід's «Справи», where it would otherwise wait for a sheet nobody will fill. Whoever may
/// open the sheet may do either; asking for what already stands changes nothing.
/// </summary>
public sealed record SetOccurrenceNotHeldCommand(Guid KurinKey, Guid AgendaItemKey, DateTime OccurrenceStartUtc, bool NotHeld)
    : IRequest<ServiceResult<Unit>>;

internal sealed class SetOccurrenceNotHeldCommandHandler(
    ScoreAccessService access,
    IUnitOfWork score,
    IAgendaModule agenda,
    IKurinModule kurins,
    ICurrentUserContext currentUser,
    TimeProvider time,
    IKraiModule profiles,
    IJournalModule audit)
    : IRequestHandler<SetOccurrenceNotHeldCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(SetOccurrenceNotHeldCommand request, CancellationToken cancellationToken)
    {
        if (access.Refuse<Unit>(request.KurinKey) is { } refused)
        {
            return refused;
        }

        var occurrence = await EventOccurrenceModel.LoadAsync(agenda, profiles, request.KurinKey, request.AgendaItemKey, request.OccurrenceStartUtc, cancellationToken);
        if (occurrence is null)
        {
            return ScoreErrors.NotFound<Unit>("There is no such event, or it does not meet that day.");
        }

        var groupKeys = (await kurins.GetGroupNamesAsync(request.KurinKey, cancellationToken)).Keys;
        if (!await access.MayMarkAnyoneAsync(request.KurinKey, groupKeys, cancellationToken))
        {
            return ScoreErrors.Refused<Unit>();
        }

        var standing = await score.ScoreNotHeldOccurrences.FindAsync(request.AgendaItemKey, occurrence.StartUtc, cancellationToken);
        if (request.NotHeld == standing is not null)
        {
            return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
        }

        if (request.NotHeld)
        {
            if (await score.ScoreAttendances.AnyAtOccurrenceAsync(request.AgendaItemKey, occurrence.StartUtc, cancellationToken))
            {
                return ServiceResult<Unit>.Failure(ResultType.Conflict, ScoreErrors.OccurrenceHasAttendance, "Someone is marked present at this occurrence, so it took place.");
            }

            var now = time.GetUtcNow().UtcDateTime;
            score.ScoreNotHeldOccurrences.Create(new ScoreNotHeldOccurrence
            {
                KurinKey = request.KurinKey,
                AgendaItemKey = request.AgendaItemKey,
                OccurrenceStartUtc = occurrence.StartUtc,
                MarkedByUserKey = currentUser.UserId,
                MarkedAtUtc = now,
                CreatedDate = now,
                UpdatedDate = now
            }, cancellationToken);
        }
        else
        {
            score.ScoreNotHeldOccurrences.Delete(standing!, cancellationToken);
        }

        await RecordAsync(audit, request.KurinKey, occurrence, request.NotHeld, cancellationToken);
        try
        {
            await score.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRowException)
        {
            // Someone else said the same a moment earlier: what was asked for stands.
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }

    /// <summary>The journal entry for either way, also written when a mark takes «did not take place» back.</summary>
    internal static Task RecordAsync(IJournalModule audit, Guid kurinKey, EventOccurrenceModel occurrence, bool notHeld, CancellationToken cancellationToken) =>
        audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Agenda,
                notHeld ? JournalActionRules.Agenda.OccurrenceNotHeld : JournalActionRules.Agenda.OccurrenceHeld,
                occurrence.Event.AgendaItemKey,
                occurrence.Label,
                KurinKey: kurinKey),
            cancellationToken);
}
