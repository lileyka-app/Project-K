using ProjectK.BusinessLogic.Modules.ScoreModule.Models;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.ScoreModule;
using ProjectK.Common.Models.ScoreModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Services;

/// <summary>Opens a kurin's <see cref="ScoreBookModel"/>: the one place that knows what a read needs.</summary>
internal sealed class ScoreBookService
{
    private readonly IUnitOfWork _score;
    private readonly IAgendaDirectory _agenda;
    private readonly IKurinDirectory _kurins;
    private readonly IMembershipDirectory _memberships;
    private readonly IMemberDirectory _members;
    private readonly IScoreFactService _facts;
    private readonly TimeProvider _time;

    public ScoreBookService(
        IUnitOfWork score,
        IAgendaDirectory agenda,
        IKurinDirectory kurins,
        IMembershipDirectory memberships,
        IMemberDirectory members,
        IScoreFactService facts,
        TimeProvider time)
    {
        _score = score;
        _agenda = agenda;
        _kurins = kurins;
        _memberships = memberships;
        _members = members;
        _facts = facts;
        _time = time;
    }

    public async Task<ScoreBookModel> OpenAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
        var settings = await _score.KurinScoreSettings.GetForKurinAsync(kurinKey, cancellationToken);
        var rules = await _score.ScoreRules.GetForKurinAsync(kurinKey, cancellationToken);
        var rates = await _score.ScoreAttendanceRates.GetForKurinAsync(kurinKey, cancellationToken);
        var items = await _score.ScoreItems.GetForKurinAsync(kurinKey, cancellationToken);
        var stages = await _score.ScoreStages.GetForKurinAsync(kurinKey, cancellationToken);
        var moves = await _score.ScoreGroupMoves.GetForKurinAsync(kurinKey, cancellationToken);
        var attendances = await _score.ScoreAttendances.GetForKurinAsync(kurinKey, cancellationToken);
        var entries = await _score.ScoreEntries.GetForKurinAsync(kurinKey, cancellationToken);
        var kurinFacts = await _facts.ForKurinAsync(kurinKey, cancellationToken);

        var inKurin = (await _memberships.GetInKurinAsync(kurinKey, cancellationToken)).ToDictionary(m => m.MembershipKey);
        var current = (await _memberships.GetPeopleInKurinAsync(kurinKey, cancellationToken)).Select(p => p.Person).ToList();

        // The kurin's people are those who stand in it now, but a youth who left still has a row in
        // their гурток's table below; read them by key, or that row is named «—».
        var currentKeys = current.Select(p => p.MemberKey).ToHashSet();
        var leftKeys = inKurin.Values.Select(m => m.MemberKey).Where(key => !currentKeys.Contains(key)).Distinct().ToList();
        var left = leftKeys.Count == 0
            ? []
            : await _members.GetByKeysAsync(leftKeys, cancellationToken) ?? [];
        var people = current.Concat(left).GroupBy(p => p.MemberKey).Select(g => g.First()).ToList();
        var groupNames = await _kurins.GetGroupNamesAsync(kurinKey, cancellationToken);

        // The ledger prices a mark by its event's group, so every marked event's group is read at once.
        var eventKeys = attendances.Select(a => a.AgendaItemKey).Distinct().ToList();
        var eventCategories = await _agenda.GetCategoryKeysAsync(eventKeys, cancellationToken);

        var youths = inKurin.Values
            .Where(m => m.Kind == MembershipKind.Youth)
            // A youth who left keeps the гурток they left from: what they earned before leaving, and
            // the days they were there, still count for it. LeftOn bounds the days.
            .Select(m => new ScoreMemberModel(
                m.MembershipKey,
                m.GroupKey,
                DateOnly.FromDateTime(m.JoinedAtUtc),
                m.LeftAtUtc is { } left ? DateOnly.FromDateTime(left) : null))
            .ToList();

        var algorithm = settings?.Algorithm ?? ScoreAlgorithm.Average;
        var ledger = new ScoreLedgerModel(algorithm, today, youths, moves, rules, rates, eventCategories, attendances, entries, kurinFacts);

        var firstDay = attendances.Select(a => DateOnly.FromDateTime(a.OccurrenceStartUtc))
            .Concat(entries.Select(e => e.OccurredOn))
            .Concat(kurinFacts.Select(f => f.On))
            .DefaultIfEmpty(today)
            .Min();

        return new ScoreBookModel(
            kurinKey, today, algorithm, ledger, inKurin,
            people.ToDictionary(p => p.MemberKey),
            MemberSummaryRules.ByAccount(people),
            groupNames, rules, rates, items, stages, entries, attendances, firstDay);
    }

    public async Task<ScoreAttendanceModel> OpenAttendanceAsync(Guid kurinKey, CancellationToken cancellationToken)
    {
        var rates = await _score.ScoreAttendanceRates.GetForKurinAsync(kurinKey, cancellationToken);
        var attendances = await _score.ScoreAttendances.GetForKurinAsync(kurinKey, cancellationToken);
        var notHeld = await _score.ScoreNotHeldOccurrences.GetForKurinAsync(kurinKey, cancellationToken);
        return new ScoreAttendanceModel(rates, attendances, notHeld);
    }

    /// <summary>Whether one occurrence was said not to have taken place, and by whom; null when it was not.</summary>
    public Task<ScoreNotHeldOccurrence?> NotHeldAsync(Guid agendaItemKey, DateTime occurrenceStartUtc, CancellationToken cancellationToken) =>
        _score.ScoreNotHeldOccurrences.FindAsync(agendaItemKey, occurrenceStartUtc, cancellationToken);
}
