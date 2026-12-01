using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Archive;

/// <summary>
/// Turns on the archive's danger zone for the Звʼязковий after they prove themselves again, with
/// the password or with an authenticator or recovery code. Every attempt is journalled, the wrong
/// ones without what was typed, and the rest of the kurin's leadership hears of the right one.
/// </summary>
public sealed record EnterArchiveDangerZoneCommand(Guid KurinKey, string? Password, string? Code) : IRequest<ServiceResult<ArchiveDangerZoneDto>>;

internal sealed class EnterArchiveDangerZoneCommandHandler(
    IUnitOfWork unitOfWork,
    ArchiveService archive,
    IIdentityModule reauthentication,
    ICurrentUserContext currentUser,
    ICurrentMember currentMember,
    IJournalModule audit,
    IDomainEventPublisher events)
    : IRequestHandler<EnterArchiveDangerZoneCommand, ServiceResult<ArchiveDangerZoneDto>>
{
    public async Task<ServiceResult<ArchiveDangerZoneDto>> Handle(EnterArchiveDangerZoneCommand request, CancellationToken cancellationToken)
    {
        if (await archive.ReachAsync(request.KurinKey, ResourceAction.Delete, cancellationToken) is not { KurinWide: true }
            || currentUser.UserId is not { } userKey)
        {
            return ServiceResult<ArchiveDangerZoneDto>.Failure(ResultType.Forbidden, KurinErrors.ArchiveOutOfReach, "Only the Звʼязковий deletes from the archive.");
        }

        var proof = await reauthentication.VerifyAsync(userKey, request.Password, request.Code, cancellationToken);
        var method = proof.Method == ReauthenticationMethod.Password ? "password" : "code";
        switch (proof.Outcome)
        {
            case ReauthenticationOutcome.Paused:
                return ServiceResult<ArchiveDangerZoneDto>.Failure(ResultType.TooManyRequests, KurinErrors.TooManyAttempts, "Too many wrong attempts; try later.");
            case ReauthenticationOutcome.NoSecondFactor:
                return ServiceResult<ArchiveDangerZoneDto>.Failure(ResultType.BadRequest, KurinErrors.NoSecondFactor, "The account has no second factor; use the password.");
            case ReauthenticationOutcome.Wrong:
                // Not 401: the session is fine, and the client would take a 401 for a lost one.
                await audit.RecordAsync(ArchiveService.JournalEntry(JournalActionRules.Archive.DangerZoneRefused, userKey, request.KurinKey, "method", method), cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<ArchiveDangerZoneDto>.Failure(ResultType.BadRequest, KurinErrors.WrongCredentials, "Wrong password or code.");
        }

        var (ticket, entry) = archive.OpenZone(userKey, request.KurinKey, proof.SecurityStamp!);
        await audit.RecordAsync(ArchiveService.JournalEntry(JournalActionRules.Archive.DangerZoneEntered, userKey, request.KurinKey, "method", method), cancellationToken);
        // An administrator acting in the kurin has no member card; the leadership is told the account's name.
        var actor = (await currentMember.FindAsync(cancellationToken))?.FullName ?? proof.AccountName ?? string.Empty;
        await events.PublishAsync(new ArchiveDangerZoneEntered(request.KurinKey, actor, userKey), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ServiceResult<ArchiveDangerZoneDto>(ResultType.Success, new ArchiveDangerZoneDto(ticket, entry.ExpiresUtc, entry.DeletionsLeft));
    }
}
