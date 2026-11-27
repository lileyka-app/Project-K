using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.JournalModule;
using MembershipEntity = ProjectK.Common.Entities.KurinModule.Membership;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// Opening and closing a membership the way every path does it: the row, the kurin's journal and,
/// for a closing, the word to whoever counts time in the kurin. Nothing here saves — the caller saves
/// once, so a transfer that closes one kurin and opens another commits as one change.
/// </summary>
internal sealed class MembershipMoveService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJournalModule _audit;
    private readonly IDomainEventPublisher _events;
    private readonly IDuesModule _dues;
    private readonly TimeProvider _time;

    public MembershipMoveService(IUnitOfWork unitOfWork, IJournalModule audit, IDomainEventPublisher events, IDuesModule dues, TimeProvider time)
    {
        _time = time;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _events = events;
        _dues = dues;
    }

    /// <summary>
    /// What keeps a person in a kurin: dues they still owe it for quarters already behind them, over
    /// every stretch of theirs there — an account from a гурток they stood in years ago included. Debt
    /// does not leave with the person.
    /// </summary>
    public async Task<decimal> OwedToLeaveAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken)
    {
        var stretchesHere = (await _unitOfWork.Memberships.GetRecordsForMemberAsync(memberKey, cancellationToken))
            .Where(m => m.KurinKey == kurinKey)
            .Select(m => m.MembershipKey)
            .ToList();
        return await _dues.GetOwedAsync(kurinKey, stretchesHere, cancellationToken);
    }

    /// <summary>
    /// Closes a membership now, recorded while the гурток is still known. What other kurins still ask
    /// this one about the person lapses: there is nobody here to let go any more.
    /// </summary>
    public async Task CloseAsync(MembershipEntity membership, string personName, CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow().UtcDateTime;
        membership.LeftAtUtc = now;

        // A request answered in this same unit of work is still pending in the database, not here.
        foreach (var asked in (await _unitOfWork.MembershipTransfers.GetPendingFromAsync(membership.MemberKey, membership.KurinKey, cancellationToken))
                     .Where(r => r.Status == MembershipTransferStatus.Pending))
        {
            asked.Lapse(now);
        }

        var group = membership.GroupKey is { } groupKey
            ? await _unitOfWork.Groups.GetByKeyAsync(groupKey, cancellationToken)
            : null;
        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Membership,
                JournalActionRules.Membership.Left,
                membership.MembershipKey,
                personName,
                membership.MemberKey,
                JournalChangeRules.Removed(("kind", membership.Kind), ("group", group?.Name)),
                KurinKey: membership.KurinKey),
            cancellationToken);

        // Announced before the save, so what the dues module settles for the quarter they left in
        // commits together with the closed membership.
        await _events.PublishAsync(
            new MembershipLeft(membership.MembershipKey, membership.KurinKey, membership.LeftAtUtc.Value),
            cancellationToken);
    }

    /// <summary>Opens a membership in a kurin, outside any гурток.</summary>
    public async Task<MembershipEntity> OpenAsync(MemberSummaryModel person, Guid kurinKey, MembershipKind kind, CancellationToken cancellationToken)
    {
        var membership = new MembershipEntity
        {
            MemberKey = person.MemberKey,
            UserKey = person.UserKey,
            KurinKey = kurinKey,
            Kind = kind,
            JoinedAtUtc = _time.GetUtcNow().UtcDateTime
        };

        _unitOfWork.Memberships.Open(membership);
        await _audit.RecordAsync(
            new KurinJournalEntryModel(
                JournalArea.Membership,
                JournalActionRules.Membership.Joined,
                membership.MembershipKey,
                person.FullName,
                person.MemberKey,
                JournalChangeRules.Added(("kind", kind), ("group", (string?)null)),
                KurinKey: kurinKey),
            cancellationToken);
        return membership;
    }
}
