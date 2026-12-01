using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Archive;

/// <summary>
/// Deletes a dissolved гурток for good, in the danger zone, with its провід, that провід's history
/// and the stretches people spent in it. A standing гурток is dissolved first.
/// </summary>
public sealed record DeleteDissolvedGroupCommand(Guid KurinKey, Guid GroupKey, string? Ticket) : IRequest<ServiceResult<ArchiveDeletionDto>>;

internal sealed class DeleteDissolvedGroupCommandHandler(
    IUnitOfWork unitOfWork,
    ArchiveService archive,
    IJournalModule audit)
    : IRequestHandler<DeleteDissolvedGroupCommand, ServiceResult<ArchiveDeletionDto>>
{
    public async Task<ServiceResult<ArchiveDeletionDto>> Handle(DeleteDissolvedGroupCommand request, CancellationToken cancellationToken)
    {
        var (pass, refusal) = await archive.PassAsync(request.KurinKey, request.Ticket, cancellationToken);
        if (pass is null)
        {
            return refusal!;
        }

        var group = await unitOfWork.Archive.FindDissolvedGroupAsync(request.KurinKey, request.GroupKey, cancellationToken);
        if (group is null)
        {
            return ServiceResult<ArchiveDeletionDto>.Failure(ResultType.NotFound, KurinErrors.ArchiveRecordNotFound, "No such dissolved гурток in this kurin.");
        }

        if (await archive.SpendAsync(pass, request.KurinKey, cancellationToken) is not { } left)
        {
            return ArchiveService.Closed();
        }

        var holdings = await unitOfWork.Archive.RemoveDissolvedGroupAsync(group.GroupKey, cancellationToken);
        await audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Archive,
                JournalActionRules.Archive.GroupDeleted,
                group.GroupKey,
                group.Name,
                Changes: JournalChangeRules.Removed(
                    ("group", group.Name),
                    ("dissolvedOn", DateOnly.FromDateTime(group.DissolvedAtUtc)),
                    ("offices", holdings == 0 ? null : holdings)),
                KurinKey: request.KurinKey),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ServiceResult<ArchiveDeletionDto>(ResultType.Success, new ArchiveDeletionDto(left));
    }
}
