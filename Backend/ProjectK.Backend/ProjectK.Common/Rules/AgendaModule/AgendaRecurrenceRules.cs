using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Models.AgendaModule;

namespace ProjectK.Common.Rules.AgendaModule;

/// <summary>
/// Expands a recurrence rule into concrete occurrences inside a query window. The rule is deliberately
/// simple (frequency + interval + weekly weekday mask + end date/count) and expansion happens on the
/// server, so the calendar never needs an rrule client. Occurrences are produced in chronological order
/// from the series start so the <c>count</c> limit is honoured across the whole series, not just the window.
/// <para>
/// The series repeats by the clock on the wall, not by the UTC instant: сходини at 18:30 stay at 18:30
/// after the clocks go back. Stepping the stored UTC start by whole days moved every occurrence after
/// the last Sunday of October an hour earlier (found live, 1.1.4). Occurrences are therefore stepped in
/// the kurin's zone (its край's, see <see cref="KurinTimeZoneRules"/>) and converted back; a time the zone skips
/// (the spring gap) lands an hour later.
/// </para>
/// <para>
/// The key an answer is stored under for one occurrence of an event: null for a one-off event, the
/// occurrence start for a series. Checked against the same expansion the calendar renders, so an
/// answer cannot be filed under a day the series does not meet on.
/// </para>
/// </summary>
public static class AgendaRecurrenceRules
{
    // Guards an open-ended weekly series with a distant window from spinning forever.
    private const int SafetyCap = 1000;

    /// <summary>
    /// The zone of a kurin whose край sets none. Set once at startup from <c>Agenda:TimeZone</c>;
    /// defaults to Kyiv.
    /// </summary>
    public static TimeZoneInfo DefaultZone { get; set; } = ResolveZone("Europe/Kyiv");

    /// <summary>The zone behind an IANA id, or UTC when it is unknown — a bad setting must not take the calendar down.</summary>
    public static TimeZoneInfo ResolveZone(string? timeZoneId)
        => !string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone)
            ? zone
            : TimeZoneInfo.Utc;

    public static IEnumerable<AgendaOccurrenceModel> Expand(AgendaItem item, DateTime windowFrom, DateTime windowTo, TimeZoneInfo zone)
    {
        if (!item.StartUtc.HasValue)
        {
            yield break;
        }

        var start = DateTime.SpecifyKind(item.StartUtc.Value, DateTimeKind.Utc);
        var duration = (item.EndUtc ?? start) - start;
        var hasEnd = item.EndUtc.HasValue;

        if (item.RecurrenceFrequency == RecurrenceFrequency.None)
        {
            yield return new AgendaOccurrenceModel(item.StartUtc.Value, item.EndUtc);
            yield break;
        }

        var interval = Math.Max(1, item.RecurrenceInterval);
        var seriesEnd = item.RecurrenceEndUtc;
        var maxCount = item.RecurrenceCount;
        var produced = 0;

        // Stepped on the wall clock of the zone, each step taken back to the instant it names.
        var localStart = TimeZoneInfo.ConvertTimeFromUtc(start, zone);
        var localWindowTo = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(windowTo, DateTimeKind.Utc), zone);

        foreach (var localOcc in EnumerateStarts(item, localStart, interval, localWindowTo))
        {
            var occStart = ToUtc(localOcc, zone);
            if (SeriesIsOver(produced, maxCount, seriesEnd, occStart))
            {
                yield break;
            }

            produced++;

            var occEnd = occStart + duration;
            if (occEnd >= windowFrom && occStart <= windowTo)
            {
                yield return new AgendaOccurrenceModel(occStart, hasEnd ? occEnd : null);
            }
        }
    }

    private static bool SeriesIsOver(int produced, int? maxCount, DateTime? seriesEnd, DateTime occStart)
        => produced >= SafetyCap
            || (maxCount.HasValue && produced >= maxCount.Value)
            || (seriesEnd.HasValue && occStart > seriesEnd.Value);

    /// <summary>A wall-clock moment as the instant it names; a moment the zone skips is taken an hour later.</summary>
    private static DateTime ToUtc(DateTime local, TimeZoneInfo zone)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(unspecified))
        {
            unspecified = unspecified.AddHours(1);
        }

        return TimeZoneInfo.ConvertTimeToUtc(unspecified, zone);
    }

    private static IEnumerable<DateTime> EnumerateStarts(AgendaItem item, DateTime start, int interval, DateTime windowTo)
    {
        return item.RecurrenceFrequency switch
        {
            RecurrenceFrequency.Weekly => WeeklyStarts(item, start, interval, windowTo),
            RecurrenceFrequency.Monthly => SteppedStarts(windowTo, k => AddMonthsExact(start, k * interval)),
            RecurrenceFrequency.Yearly => SteppedStarts(windowTo, k => AddYearsExact(start, k * interval)),
            _ => Enumerable.Empty<DateTime>()
        };
    }

    private static IEnumerable<DateTime> WeeklyStarts(AgendaItem item, DateTime start, int interval, DateTime windowTo)
    {
        var mask = item.RecurrenceByWeekday == 0 ? 1 << (int)start.DayOfWeek : item.RecurrenceByWeekday;
        var timeOfDay = start.TimeOfDay;
        var weekStart = DateTime.SpecifyKind(start.Date.AddDays(-(int)start.DayOfWeek), start.Kind);

        for (var baseDate = weekStart; baseDate <= windowTo.Date.AddDays(7); baseDate = baseDate.AddDays(interval * 7))
        {
            for (var day = 0; day < 7; day++)
            {
                if ((mask & (1 << day)) == 0)
                {
                    continue;
                }

                var occ = baseDate.AddDays(day) + timeOfDay;
                if (occ < start)
                {
                    continue;
                }

                yield return occ;
            }
        }
    }

    private static IEnumerable<DateTime> SteppedStarts(DateTime windowTo, Func<int, DateTime?> at)
    {
        var k = 0;
        for (var occ = at(k); occ is not null || k <= SafetyCap; occ = at(++k))
        {
            if (occ is null)
            {
                continue;
            }

            if (occ.Value > windowTo)
            {
                yield break;
            }

            yield return occ.Value;
        }
    }

    /// <summary>Adds whole months keeping the day-of-month; returns null when the target month lacks that day.</summary>
    private static DateTime? AddMonthsExact(DateTime start, int months)
    {
        var monthIndex = start.Month - 1 + months;
        var year = start.Year + monthIndex / 12;
        var month = monthIndex % 12 + 1;
        if (start.Day > DateTime.DaysInMonth(year, month))
        {
            return null;
        }

        return new DateTime(year, month, start.Day, start.Hour, start.Minute, start.Second, start.Kind);
    }

    /// <summary>Adds whole years keeping month/day; returns null for 29 Feb in a non-leap target year.</summary>
    private static DateTime? AddYearsExact(DateTime start, int years)
    {
        var year = start.Year + years;
        if (start.Day > DateTime.DaysInMonth(year, start.Month))
        {
            return null;
        }

        return new DateTime(year, start.Month, start.Day, start.Hour, start.Minute, start.Second, start.Kind);
    }

    /// <summary>
    /// Resolves the requested occurrence to its stored key. A one-off event accepts no occurrence
    /// (or its own start); a series requires one that the rule really produces. False means the
    /// request named a day that is not an occurrence of this item. <paramref name="zone"/> is the kurin's.
    /// </summary>
    public static bool TryResolveKey(AgendaItem item, DateTime? requestedStartUtc, TimeZoneInfo zone, out DateTime? key)
    {
        key = null;
        if (item.RecurrenceFrequency == RecurrenceFrequency.None)
        {
            return requestedStartUtc is null || !item.StartUtc.HasValue || SameInstant(requestedStartUtc.Value, item.StartUtc.Value);
        }

        if (requestedStartUtc is null || !item.StartUtc.HasValue)
        {
            return false;
        }

        var wanted = DateTime.SpecifyKind(requestedStartUtc.Value, DateTimeKind.Utc);
        var found = AgendaRecurrenceRules.Expand(item, wanted.AddDays(-1), wanted.AddDays(1), zone)
            .Any(o => SameInstant(o.StartUtc, wanted));
        if (!found)
        {
            return false;
        }

        key = wanted;
        return true;
    }

    /// <summary>The stored key of an occurrence already known to be real (one the expander produced).</summary>
    public static DateTime? KeyOf(AgendaItem item, DateTime occurrenceStartUtc) =>
        item.RecurrenceFrequency == RecurrenceFrequency.None ? null : DateTime.SpecifyKind(occurrenceStartUtc, DateTimeKind.Utc);

    // EF hands back Unspecified, the request binder Utc; the ticks are what matter.
    private static bool SameInstant(DateTime a, DateTime b) => a.Ticks == b.Ticks;
}
