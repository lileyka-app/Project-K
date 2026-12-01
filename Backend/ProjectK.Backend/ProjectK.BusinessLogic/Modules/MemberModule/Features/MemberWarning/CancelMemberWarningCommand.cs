using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.MemberWarning;

public sealed class CancelMemberWarningCommand : IRequest<ServiceResult<MemberWarningDto>>
{
    public CancelMemberWarningCommand(Guid memberKey, Guid warningKey)
    {
        MemberKey = memberKey;
        WarningKey = warningKey;
    }

    public Guid MemberKey { get; }
    public Guid WarningKey { get; }
}

internal sealed class CancelMemberWarningCommandHandler(
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUserContext,
    TimeProvider timeProvider,
    IIdentityModule access,
    IJournalModule audit)
    : IRequestHandler<CancelMemberWarningCommand, ServiceResult<MemberWarningDto>>
{
    public async Task<ServiceResult<MemberWarningDto>> Handle(CancelMemberWarningCommand request, CancellationToken cancellationToken)
    {
        if (!currentUserContext.UserId.HasValue)
        {
            return ServiceResult<MemberWarningDto>.Failure(ResultType.Unauthorized, MemberErrors.Unauthorized, "The access token carries no readable user identity.");
        }

        var warning = await unitOfWork.MemberWarnings.GetByKeyAsync(request.WarningKey, cancellationToken);
        if (warning is null || warning.MemberKey != request.MemberKey)
        {
            return ServiceResult<MemberWarningDto>.Failure(ResultType.NotFound, MemberErrors.WarningNotFound, "No such warning on this member.");
        }

        if (warning.RevokedAtUtc.HasValue || warning.ExpiresAtUtc <= timeProvider.GetUtcNow().UtcDateTime)
        {
            return ServiceResult<MemberWarningDto>.Failure(ResultType.Conflict, MemberErrors.WarningNotActive, "The warning is already cancelled or has expired.");
        }

        if (!await MayCancelAsync(warning, currentUserContext.UserId.Value, cancellationToken))
        {
            return ServiceResult<MemberWarningDto>.Failure(ResultType.Forbidden, MemberErrors.WarningCancelNotAllowed, "You may not cancel this warning.");
        }

        warning.RevokedAtUtc = DateTime.UtcNow;
        warning.RevokedByUserKey = currentUserContext.UserId.Value;
        warning.UpdatedDate = warning.RevokedAtUtc.Value;

        await audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Warning,
                JournalActionRules.Warning.Cancelled,
                warning.MemberWarningKey,
                KurinReportRules.WarningLevel(warning.Level),
                warning.MemberKey,
                JournalChangeRules.Removed(
                    ("level", warning.Level),
                    ("issuedAtUtc", warning.IssuedAtUtc),
                    ("expiresAtUtc", warning.ExpiresAtUtc))),
            cancellationToken);

        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (changes <= 0)
        {
            return ServiceResult<MemberWarningDto>.Failure(ResultType.InternalServerError, MemberErrors.MemberNotSaved, "The cancellation could not be saved.");
        }

        var response = warning.ToDto();
        return new ServiceResult<MemberWarningDto>(ResultType.Success, response);
    }

    /// <summary>
    /// Whoever gave a пересторога may take it back while they could still give it; anyone else
    /// needs <see cref="KurinCapability.CancelWarning"/>.
    /// </summary>
    private async Task<bool> MayCancelAsync(
        Common.Entities.MemberModule.MemberWarning warning,
        Guid userKey,
        CancellationToken cancellationToken)
    {
        if (warning.IssuedByUserKey == userKey
            && (await access.CheckCapabilityAsync(
                KurinCapabilityRules.GiveWarning(warning.Level), ResourceType.Member, warning.MemberKey, cancellationToken)).IsAllowed)
        {
            return true;
        }

        return (await access.CheckCapabilityAsync(
            KurinCapability.CancelWarning, ResourceType.Member, warning.MemberKey, cancellationToken)).IsAllowed;
    }
}

