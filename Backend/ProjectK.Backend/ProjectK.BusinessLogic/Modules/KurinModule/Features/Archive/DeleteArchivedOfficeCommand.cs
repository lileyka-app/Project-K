using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Archive;

/// <summary>
/// Deletes one former holding of an office for good, in the danger zone. The journal keeps what it
/// was: who, which role, from when to when.
/// </summary>
public sealed record DeleteArchivedOfficeCommand(Guid KurinKey, Guid HistoryKey, string? Ticket) : IRequest<ServiceResult<ArchiveDeletionDto>>;

internal sealed class DeleteArchivedOfficeCommandHandler(
    IUnitOfWork unitOfWork,
    IMemberModule members,
    ArchiveService archive,
    IJournalModule audit)
    : IRequestHandler<DeleteArchivedOfficeCommand, ServiceResult<ArchiveDeletionDto>>
{
    public async Task<ServiceResult<ArchiveDeletionDto>> Handle(DeleteArchivedOfficeCommand request, CancellationToken cancellationToken)
    {
        var (pass, refusal) = await archive.PassAsync(request.KurinKey, request.Ticket, cancellationToken);
        if (pass is null)
        {
            return refusal!;
        }

        var office = await unitOfWork.Archive.FindOfficeAsync(request.KurinKey, request.HistoryKey, cancellationToken);
        if (office is null)
        {
            return ServiceResult<ArchiveDeletionDto>.Failure(ResultType.NotFound, KurinErrors.ArchiveRecordNotFound, "No such holding in this kurin.");
        }

        if (office.EndDate is null)
        {
            return ServiceResult<ArchiveDeletionDto>.Failure(ResultType.Conflict, KurinErrors.ArchiveRecordCurrent, "A current holding is ended on the провід first.");
        }

        if (pass.Reach.IsOwn(office.MemberKey))
        {
            return ServiceResult<ArchiveDeletionDto>.Failure(ResultType.Forbidden, KurinErrors.ArchiveOwnRecord, "Nobody deletes their own record.");
        }

        if (await archive.SpendAsync(pass, request.KurinKey, cancellationToken) is not { } left)
        {
            return ArchiveService.Closed();
        }

        var role = KurinRoleRules.Label(office.Role, await unitOfWork.Archive.GetRoleNamesAsync(request.KurinKey, cancellationToken));
        var holder = (await members.GetByKeysAsync([office.MemberKey], cancellationToken)).FirstOrDefault()?.FullName;

        await unitOfWork.Archive.RemoveOfficeAsync(office.HistoryKey, cancellationToken);
        await audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Archive,
                JournalActionRules.Archive.OfficeDeleted,
                office.HistoryKey,
                office.GroupName is { } groupName ? $"{role} · {groupName}" : role,
                office.MemberKey,
                JournalChangeRules.Removed(
                    ("holder", holder),
                    ("role", role),
                    ("group", office.GroupName),
                    ("startDate", office.StartDate),
                    ("endDate", office.EndDate)),
                KurinKey: request.KurinKey),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ServiceResult<ArchiveDeletionDto>(ResultType.Success, new ArchiveDeletionDto(left));
    }
}
