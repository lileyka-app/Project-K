using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Archive;

/// <summary>
/// Deletes a dissolved гурток for good, in the danger zone, with its провід, that провід's history
/// and the stretches people spent in it. A standing гурток is dissolved first.
/// </summary>
public sealed record DeleteDissolvedGroupCommand(Guid KurinKey, Guid GroupKey, string? Ticket) : IRequest<ServiceResult<ArchiveDeletionDto>>;

internal sealed class DeleteDissolvedGroupCommandHandler : IRequestHandler<DeleteDissolvedGroupCommand, ServiceResult<ArchiveDeletionDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ArchiveDeletionService _gate;
    private readonly IJournalModule _audit;

    public DeleteDissolvedGroupCommandHandler(IUnitOfWork unitOfWork, ArchiveDeletionService gate, IJournalModule audit)
    {
        _unitOfWork = unitOfWork;
        _gate = gate;
        _audit = audit;
    }

    public async Task<ServiceResult<ArchiveDeletionDto>> Handle(DeleteDissolvedGroupCommand request, CancellationToken cancellationToken)
    {
        var (pass, refusal) = await _gate.OpenAsync(request.KurinKey, request.Ticket, cancellationToken);
        if (pass is null)
        {
            return refusal!;
        }

        var group = await _unitOfWork.Archive.FindDissolvedGroupAsync(request.KurinKey, request.GroupKey, cancellationToken);
        if (group is null)
        {
            return ServiceResult<ArchiveDeletionDto>.Failure(ResultType.NotFound, KurinErrors.ArchiveRecordNotFound, "No such dissolved гурток in this kurin.");
        }

        if (await _gate.SpendAsync(pass, request.KurinKey, cancellationToken) is not { } left)
        {
            return ArchiveDeletionService.Closed();
        }

        var holdings = await _unitOfWork.Archive.RemoveDissolvedGroupAsync(group.GroupKey, cancellationToken);
        await _audit.RecordAsync(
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
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ServiceResult<ArchiveDeletionDto>(ResultType.Success, new ArchiveDeletionDto(left));
    }
}
