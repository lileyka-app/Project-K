using ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;
using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;
using MembershipEntity = ProjectK.Common.Entities.KurinModule.Membership;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// Opening and closing a membership the way every path does it: the row, the kurin's journal and,
/// for a closing, the roles held there and the word to whoever counts time in the kurin; and the route a move takes — who answers
/// a request and which kurins it may ask. Nothing here saves — the caller saves once, so a transfer that
/// closes one kurin and opens another commits as one change.
/// </summary>
internal sealed class MembershipMoveService(
    IUnitOfWork unitOfWork,
    IJournalModule audit,
    IDomainEventPublisher events,
    IDuesModule dues,
    TimeProvider time,
    IMemberModule members,
    IBackendCacheService cache)
{
    /// <summary>
    /// What keeps a person in a kurin: dues they still owe it for quarters already behind them, over
    /// every stretch of theirs there — an account from a гурток they stood in years ago included. Debt
    /// does not leave with the person.
    /// </summary>
    public async Task<decimal> OwedToLeaveAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken)
    {
        var stretchesHere = (await unitOfWork.Memberships.GetRecordsForMemberAsync(memberKey, cancellationToken))
            .Where(m => m.KurinKey == kurinKey)
            .Select(m => m.MembershipKey)
            .ToList();
        return await dues.GetOwedAsync(kurinKey, stretchesHere, cancellationToken);
    }

    /// <summary>
    /// Closes a membership now, recorded while the гурток is still known. What other kurins still ask
    /// this one about the person lapses: there is nobody here to let go any more. Every role they hold
    /// in this kurin ends the same day, the гуртки they run as впорядник included; coming back does not
    /// bring it back.
    /// </summary>
    public async Task CloseAsync(MembershipEntity membership, MemberSummaryModel? person, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var personName = person?.FullName ?? string.Empty;
        membership.LeftAtUtc = now;
        await EndOfficesAsync(membership, person, DateOnly.FromDateTime(now), cancellationToken);
        await RevokeAssignmentsAsync(membership, person, now, cancellationToken);

        // A request answered in this same unit of work is still pending in the database, not here.
        foreach (var asked in (await unitOfWork.MembershipTransfers.GetPendingFromAsync(membership.MemberKey, membership.KurinKey, cancellationToken))
                     .Where(r => r.Status == MembershipTransferStatus.Pending))
        {
            asked.Lapse(now);
        }

        var group = membership.GroupKey is { } groupKey
            ? await unitOfWork.Groups.GetByKeyAsync(groupKey, cancellationToken)
            : null;
        await audit.RecordAsync(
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
        await events.PublishAsync(
            new MembershipLeft(membership.MembershipKey, membership.KurinKey, membership.LeftAtUtc.Value),
            cancellationToken);
    }

    private async Task EndOfficesAsync(MembershipEntity membership, MemberSummaryModel? person, DateOnly on, CancellationToken cancellationToken)
    {
        var ended = await unitOfWork.Leaderships.CloseForMemberInKurinAsync(membership.MemberKey, membership.KurinKey, on, cancellationToken);
        if (ended.Count == 0)
        {
            return;
        }

        var kurin = await unitOfWork.Kurins.GetByKeyAsync(membership.KurinKey, cancellationToken);
        var kurinNames = KurinRoleRules.Read(kurin?.RoleNames);
        foreach (var office in ended)
        {
            await audit.RecordAsync(
                new KurinJournalEntryModel(
                    JournalArea.Office,
                    JournalActionRules.Office.Ended,
                    office.LeadershipKey,
                    KurinRoleRules.Label(office.Role, kurinNames, person?.IsPlastunka ?? false),
                    membership.MemberKey,
                    JournalChangeRules.Of(("holder", person?.FullName, null)),
                    KurinKey: membership.KurinKey),
                cancellationToken);
        }

        // The led-group sets are read from offices and must not lag behind the ones just ended.
        cache.Invalidate(BackendCacheRules.MentorScopeReads);
    }

    private async Task RevokeAssignmentsAsync(MembershipEntity membership, MemberSummaryModel? person, DateTime now, CancellationToken cancellationToken)
    {
        if ((person?.UserKey ?? membership.UserKey) is not { } userKey)
        {
            return;
        }

        var groupNames = (await unitOfWork.MentorAssignments.GetActiveGroupsAsync(userKey, membership.KurinKey, cancellationToken))
            .ToDictionary(group => group.GroupKey, group => group.Name);
        if (groupNames.Count == 0)
        {
            return;
        }

        var active = (await unitOfWork.MentorAssignments.GetByMentorUserKeyAsync(userKey, cancellationToken))
            .Where(assignment => assignment.RevokedAtUtc is null && groupNames.ContainsKey(assignment.GroupKey));
        foreach (var assignment in active)
        {
            assignment.RevokedAtUtc = now;
            await audit.RecordAsync(
                new KurinJournalEntryModel(
                    JournalArea.Office,
                    JournalActionRules.Office.MentorRevoked,
                    assignment.MentorAssignmentKey,
                    KurinReportRules.LeadershipRole(OfficeRole.Vykhovnyk, person?.IsPlastunka ?? false),
                    membership.MemberKey,
                    JournalChangeRules.Removed(("group", groupNames[assignment.GroupKey])),
                    KurinKey: membership.KurinKey),
                cancellationToken);
        }

        cache.Invalidate(BackendCacheRules.MentorScopeReads);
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
            JoinedAtUtc = time.GetUtcNow().UtcDateTime
        };

        unitOfWork.Memberships.Open(membership);
        await audit.RecordAsync(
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

    /// <summary>The route as the asking kurin's screen reads it, with the kurins to choose from named.</summary>
    public async Task<MembershipTransferOptionsDto> TransferOptionsAsync(Guid memberKey, Guid toKurinKey, CancellationToken cancellationToken)
    {
        var route = await RouteAsync(memberKey, toKurinKey, cancellationToken);
        var kurins = new List<MembershipTransferKurinDto>(route.AskableKurinKeys.Count);
        foreach (var kurinKey in route.AskableKurinKeys)
        {
            kurins.Add((await unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken)).ToRequestKurinDto(kurinKey));
        }

        return new MembershipTransferOptionsDto(route.ToSenior, route.JoinsAtOnce, route.PersonAnswers, route.TransferAllowed, kurins, route.StillYouth, route.AlongsideAllowed);
    }

    public async Task<MembershipTransferOptionsModel> RouteAsync(Guid memberKey, Guid toKurinKey, CancellationToken cancellationToken)
    {
        var memberUserKey = (await members.FindAsync(memberKey, cancellationToken))?.UserKey;
        var toKurin = await unitOfWork.Kurins.GetByKeyAsync(toKurinKey, cancellationToken);
        var toSenior = toKurin is not null && KurinUladRules.IsSenior(toKurin.Branch);

        var open = (await unitOfWork.Memberships.GetRecordsForMemberAsync(memberKey, cancellationToken))
            .Where(m => m.LeftAtUtc is null && m.KurinKey != toKurinKey)
            .ToList();

        var route = Route(toSenior, memberUserKey.HasValue, open) with
        {
            AlongsideAllowed = toKurin is null || !KurinUladRules.WouldStandInTwo(toKurin.Branch, open.Select(m => m.Branch))
        };
        if (!toSenior)
        {
            return route;
        }

        // Someone still in УПЮ is not a senior kurin's to ask: the counting ступені and the kurins they
        // stand in decide, as on their card. Moving up from УПЮ is a step of its own.
        // Someone who stands nowhere has no Звʼязковий to confirm the senior ступінь they entered for
        // themselves, so here it counts: otherwise no senior kurin could ever ask for them.
        var levels = (await members.GetLevelsAsync(memberKey, cancellationToken)).ToList();
        if (open.Count == 0)
        {
            levels.AddRange((await members.GetWaitingLevelsAsync([memberKey], cancellationToken)).Select(waiting => waiting.PlastLevel));
        }

        return route with { StillYouth = UladRules.Of(levels, open.Select(m => m.Branch)) == Ulad.UPYu };
    }

    private static MembershipTransferOptionsModel Route(bool toSenior, bool hasAccount, List<MembershipDto> open)
    {
        if (open.Count == 0)
        {
            // Someone who has left every kurin decides for themselves where they go next as a senior;
            // a youth kurin takes them in at once, as before.
            return toSenior && hasAccount
                ? new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: false, PersonAnswers: true, TransferAllowed: false, [])
                : new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: true, PersonAnswers: false, TransferAllowed: false, []);
        }

        var sameLine = open.Where(m => KurinUladRules.IsSenior(m.Branch) == toSenior).Select(m => m.KurinKey).Distinct().ToList();
        if (sameLine.Count > 0)
        {
            return new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: false, PersonAnswers: false, TransferAllowed: true, sameLine);
        }

        var youthIn = open
            .Where(m => !KurinUladRules.IsSenior(m.Branch) && m.Kind == MembershipKind.Youth)
            .Select(m => m.KurinKey).Distinct().ToList();
        if (toSenior && youthIn.Count > 0)
        {
            return new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: false, PersonAnswers: false, TransferAllowed: false, youthIn);
        }

        return hasAccount
            ? new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: false, PersonAnswers: true, TransferAllowed: false, [])
            // Without an account there is nobody to answer but the kurin they stand in.
            : new MembershipTransferOptionsModel(toSenior, JoinsAtOnce: false, PersonAnswers: false, TransferAllowed: false,
                open.Select(m => m.KurinKey).Distinct().ToList());
    }
}
