using MediatR;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Archive;

/// <summary>
/// Deletes a membership that has ended, in the danger zone, as if the person had never been in the
/// kurin: the membership, the гуртки it passed through, and the offices they held here in that time.
/// The person stays — their probes, badges and awards are theirs — and so do the kurin's books.
/// </summary>
public sealed record DeleteArchivedMembershipCommand(Guid KurinKey, Guid MembershipKey, string? Ticket) : IRequest<ServiceResult<ArchiveDeletionDto>>;

internal sealed class DeleteArchivedMembershipCommandHandler : IRequestHandler<DeleteArchivedMembershipCommand, ServiceResult<ArchiveDeletionDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemberModule _members;
    private readonly ArchiveDeletionService _gate;
    private readonly IJournalModule _audit;
    private readonly IDuesModule _dues;
    private readonly IDomainEventPublisher _events;

    public DeleteArchivedMembershipCommandHandler(
        IUnitOfWork unitOfWork,
        IMemberModule members,
        ArchiveDeletionService gate,
        IJournalModule audit,
        IDuesModule dues,
        IDomainEventPublisher events)
    {
        _dues = dues;
        _events = events;
        _unitOfWork = unitOfWork;
        _members = members;
        _gate = gate;
        _audit = audit;
    }

    public async Task<ServiceResult<ArchiveDeletionDto>> Handle(DeleteArchivedMembershipCommand request, CancellationToken cancellationToken)
    {
        var (pass, refusal) = await _gate.OpenAsync(request.KurinKey, request.Ticket, cancellationToken);
        if (pass is null)
        {
            return refusal!;
        }

        var membership = await _unitOfWork.Archive.FindMembershipAsync(request.KurinKey, request.MembershipKey, cancellationToken);
        if (membership is null)
        {
            return ServiceResult<ArchiveDeletionDto>.Failure(ResultType.NotFound, KurinErrors.ArchiveRecordNotFound, "No such membership in this kurin.");
        }

        if (membership.LeftAtUtc is not { } leftAt)
        {
            return ServiceResult<ArchiveDeletionDto>.Failure(ResultType.Conflict, KurinErrors.ArchiveRecordCurrent, "A current membership is ended first.");
        }

        if (pass.Reach.IsOwn(membership.MemberKey))
        {
            return ServiceResult<ArchiveDeletionDto>.Failure(ResultType.Forbidden, KurinErrors.ArchiveOwnRecord, "Nobody deletes their own record.");
        }

        // Its money would stay under a key nobody has: a debt gone, a surplus the kurin's for good.
        if (await _dues.HasLedgerAsync(request.KurinKey, [membership.MembershipKey], cancellationToken))
        {
            return ServiceResult<ArchiveDeletionDto>.Failure(ResultType.Conflict, KurinErrors.ArchiveMembershipHasDues, "The membership carries dues; it stays.");
        }

        // Seated then and never ended: deleting the membership would take an office they hold today.
        if (await _unitOfWork.Archive.HoldsOpenOfficeSinceAsync(membership.MemberKey, request.KurinKey, DateOnly.FromDateTime(leftAt), cancellationToken))
        {
            return ServiceResult<ArchiveDeletionDto>.Failure(ResultType.Conflict, KurinErrors.ArchiveOpenOffice, "An office from that time is still held; end it on the провід first.");
        }

        if (await _gate.SpendAsync(pass, request.KurinKey, cancellationToken) is not { } left)
        {
            return ArchiveDeletionService.Closed();
        }

        var person = (await _members.GetByKeysAsync([membership.MemberKey], cancellationToken)).FirstOrDefault()?.FullName ?? string.Empty;
        var joinedOn = DateOnly.FromDateTime(membership.JoinedAtUtc);
        var leftOn = DateOnly.FromDateTime(leftAt);
        var offices = await _unitOfWork.Archive.RemoveOfficesHeldAsync(membership.MemberKey, request.KurinKey, joinedOn, leftOn, cancellationToken);
        await _unitOfWork.Archive.RemoveMembershipAsync(membership.MembershipKey, cancellationToken);
        await _events.PublishAsync(new MembershipsRemoved([membership.MembershipKey]), cancellationToken);

        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Archive,
                JournalActionRules.Archive.MembershipDeleted,
                membership.MembershipKey,
                person,
                membership.MemberKey,
                JournalChangeRules.Removed(
                    ("holder", person),
                    ("kind", membership.Kind),
                    ("joinedOn", joinedOn),
                    ("leftOn", leftOn),
                    ("offices", offices == 0 ? null : offices)),
                KurinKey: request.KurinKey),
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ServiceResult<ArchiveDeletionDto>(ResultType.Success, new ArchiveDeletionDto(left));
    }
}
