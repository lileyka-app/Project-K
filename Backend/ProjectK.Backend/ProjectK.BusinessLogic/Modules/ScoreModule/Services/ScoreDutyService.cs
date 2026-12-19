using ProjectK.BusinessLogic.Modules.ScoreModule.Rules;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.ScoreModule.Services;

/// <summary>
/// «Справи» from точкування: events of the last two weeks worth points where no one at all was marked
/// present — the sheet nobody opened — unless someone said that occurrence did not take place. Only
/// for someone who scores at least one гурток there, and never in a kurin that switched точкування off.
/// </summary>
internal sealed class ScoreDutyService(
    KurinScoreService books,
    IAgendaModule agenda,
    IKraiModule profiles,
    IKurinModule kurins,
    TimeProvider time)
{
    private const int AttendanceWindowDays = 14;

    public async Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default)
    {
        if (!viewer.Rights.ForAnyGroup(ResourceType.GroupScore, ResourceAction.Create)
            || !await kurins.IsScoreEnabledAsync(viewer.KurinKey, cancellationToken))
        {
            return [];
        }

        var now = time.GetUtcNow().UtcDateTime;
        var from = now.AddDays(-AttendanceWindowDays);
        var book = await books.OpenAttendanceAsync(viewer.KurinKey, cancellationToken);
        var zone = await profiles.ForKurinAsync(viewer.KurinKey, cancellationToken);
        var settled = book.Attendances
            .Where(a => a.RemovedAtUtc is null)
            .Select(a => (a.AgendaItemKey, a.OccurrenceStartUtc))
            .ToHashSet();
        // An occurrence said not to have taken place has no sheet to fill.
        settled.UnionWith(book.NotHeld.Select(n => (n.AgendaItemKey, n.OccurrenceStartUtc)));

        var items = await agenda.GetInWindowForViewerAsync(
            viewer.Agenda, new AgendaWindowModel(from, now, zone, AgendaItemKind.Event), cancellationToken);

        return items
            .Where(candidate => book.AttendancePoints(candidate.AgendaItemKey, candidate.AgendaCategoryKey) > 0)
            .SelectMany(item => item.Occurrences
                .Select(occurrence => occurrence.StartUtc)
                .Where(startUtc => startUtc <= now && !settled.Contains((item.AgendaItemKey, startUtc)))
                .Select(startUtc => new PendingDutyModel(
                    MyDutyKind.EventWithoutAttendance,
                    1,
                    AgendaItemKey: item.AgendaItemKey,
                    OccurrenceStartUtc: DateTime.SpecifyKind(startUtc, DateTimeKind.Utc),
                    Title: item.Title,
                    CanSayNotHeld: ScoreEntryRules.MaySayNotHeld(item.IsAimedAtKurin, item.GroupTargetKeys, key => key is { } groupKey
                        ? viewer.Rights.ForGroup(ResourceType.GroupScore, ResourceAction.Create, groupKey)
                        : viewer.Rights.WholeKurin(ResourceType.GroupScore, ResourceAction.Create)))))
            .ToList();
    }
}
