using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ProjectK.BusinessLogic.Modules.AgendaModule.Models;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Extensions;
using ProjectK.Common.Models.AgendaModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Options.NotificationsModule;
using ProjectK.Common.Rules.AgendaModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.Features.CalendarFeed;

/// <summary>Where the signed-in account's calendar link stands: none, live, or switched off and why.</summary>
public sealed record GetCalendarFeedQuery : IRequest<ServiceResult<CalendarFeedStatusDto>>;

internal sealed class GetCalendarFeedQueryHandler : IRequestHandler<GetCalendarFeedQuery, ServiceResult<CalendarFeedStatusDto>>
{
    private readonly ICalendarFeedService _feeds;
    private readonly ICurrentUserContext _currentUser;

    public GetCalendarFeedQueryHandler(ICalendarFeedService feeds, ICurrentUserContext currentUser)
    {
        _feeds = feeds;
        _currentUser = currentUser;
    }

    public async Task<ServiceResult<CalendarFeedStatusDto>> Handle(GetCalendarFeedQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userKey)
        {
            return AgendaErrors.SignInRequired<CalendarFeedStatusDto>();
        }

        var feed = await _feeds.GetLatestForUserAsync(userKey, cancellationToken);
        return new ServiceResult<CalendarFeedStatusDto>(ResultType.Success, CalendarFeedMapping.ToDto(feed));
    }
}

/// <summary>
/// The iCalendar file behind a calendar link, fetched anonymously by Google, Apple or Outlook.
/// <para>
/// It carries what is the person's own across every kurin they stand in: events addressed to them,
/// their гурток or their провід, and what they raised — for a Звʼязковий too, who sees the whole
/// kurin on the web calendar but would drown in it here. Other гуртки's сходини and dated tasks are
/// options of the link.
/// </para>
/// <para>
/// A revoked link, or one of an account that can no longer sign in, answers with a notice instead
/// of the events. A calendar app shows an empty or failing subscription as nothing at all, so this is
/// the only way the person learns, in the place they look, that the link has to be replaced.
/// </para>
/// </summary>
public sealed record RenderCalendarFeedQuery(string Token) : IRequest<ServiceResult<CalendarFeedFileModel>>;

internal sealed class RenderCalendarFeedQueryHandler : IRequestHandler<RenderCalendarFeedQuery, ServiceResult<CalendarFeedFileModel>>
{
    public const string CalendarName = "Лілейка";
    private const string UidDomain = "lileyka.app";
    private const int MaxTokenLength = 128;
    private const int DefaultDurationMinutes = 60;
    private static readonly TimeSpan PastWindow = TimeSpan.FromDays(90);
    private static readonly TimeSpan FutureWindow = TimeSpan.FromDays(365);
    /// <summary>How long a revoked link keeps showing its notice; matches the cleanup of revoked links.</summary>
    private static readonly TimeSpan NoticeWindow = TimeSpan.FromDays(90);

    private readonly ICalendarFeedService _feeds;
    private readonly UserManager<AppUser> _userManager;
    private readonly AgendaViewerService _scopes;
    private readonly AgendaReadService _agenda;
    private readonly IKurinModule _kurin;
    private readonly IKraiModule _profiles;
    private readonly TimeProvider _time;
    private readonly string _siteUrl;

    public RenderCalendarFeedQueryHandler(
        ICalendarFeedService feeds,
        UserManager<AppUser> userManager,
        AgendaViewerService scopes,
        AgendaReadService agenda,
        IKurinModule kurins,
        IKraiModule profiles,
        TimeProvider time,
        IOptions<EmailOptions> site)
    {
        _feeds = feeds;
        _userManager = userManager;
        _scopes = scopes;
        _agenda = agenda;
        _kurin = kurins;
        _profiles = profiles;
        _time = time;
        _siteUrl = site.Value.BaseUrl.TrimEnd('/');
    }

    public async Task<ServiceResult<CalendarFeedFileModel>> Handle(RenderCalendarFeedQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Token) || request.Token.Length > MaxTokenLength)
        {
            return NotFound();
        }

        var feed = await _feeds.FindByTokenHashAsync(SecretRules.Sha256Hex(request.Token), cancellationToken);
        if (feed is null)
        {
            return NotFound();
        }

        var now = _time.GetUtcNow().UtcDateTime;
        if (feed.RevokedAtUtc is { } revokedAt)
        {
            return File(IcsRules.Write(CalendarName, null, Notice(feed.CalendarFeedKey, revokedAt, feed.RevokedReason, now)));
        }

        var user = await _userManager.FindByIdAsync(feed.UserId.ToString());
        if (user is null)
        {
            return NotFound();
        }

        if (!user.CanSignIn())
        {
            return File(IcsRules.Write(CalendarName, null, Notice(feed.CalendarFeedKey, now, CalendarFeedRevokeReason.Suspended, now)));
        }

        await _feeds.MarkFetchedAsync(feed.CalendarFeedKey, cancellationToken);

        var events = new List<IcsEventModel>();
        string? zoneId = null;
        var contexts = await _scopes.GetForAccountAsync(feed.UserId, cancellationToken);

        foreach (var context in contexts)
        {
            var zone = await _profiles.ForKurinAsync(context.Membership.KurinKey, cancellationToken);
            zoneId ??= zone.Id;
            events.AddRange(await EventsOfAsync(context, feed, zone, now, contexts.Count > 1, cancellationToken));
        }

        return File(IcsRules.Write(CalendarName, zoneId, events.OrderBy(e => e.StartUtc).ThenBy(e => e.Uid, StringComparer.Ordinal)));
    }

    private async Task<IReadOnlyList<IcsEventModel>> EventsOfAsync(
        AgendaKurinViewerModel context,
        ProjectK.Common.Entities.AgendaModule.CalendarFeed feed,
        TimeZoneInfo zone,
        DateTime now,
        bool severalKurins,
        CancellationToken cancellationToken)
    {
        var kurinKey = context.Membership.KurinKey;
        var from = now - PastWindow;
        var to = now + FutureWindow;

        var items = (await _agenda.GetInWindowForViewerAsync(
                context.Viewer,
                new AgendaWindowModel(from, to, zone, feed.IncludeTasks ? null : AgendaItemKind.Event, IncludeKurinSchedules: feed.IncludeSchedules, WithAnswers: true),
                cancellationToken))
            .Where(item => IsOwn(item) || feed.IncludeSchedules)
            .ToList();
        if (items.Count == 0)
        {
            return [];
        }

        var categories = (await _agenda.GetCategoriesAsync(kurinKey, includeArchived: true, cancellationToken))
            .ToDictionary(c => c.AgendaCategoryKey);
        var groupNames = feed.IncludeSchedules
            ? await _kurin.GetGroupNamesAsync(kurinKey, cancellationToken)
            : new Dictionary<Guid, string>();
        var kurinLine = severalKurins && context.Membership.KurinNumber is { } number ? $"Курінь {number}" : null;

        var rows = new List<IcsEventModel>();
        foreach (var item in items)
        {
            var category = item.AgendaCategoryKey is { } key ? categories.GetValueOrDefault(key) : null;
            var own = IsOwn(item);

            // Only what the toggle adds may be someone else's: a schedule event. Anything else a
            // whole-kurin viewer can merely see stays out of their personal calendar.
            if (!own && category?.IsKurinSchedule != true)
            {
                continue;
            }

            if (item.Kind == AgendaItemKind.Task)
            {
                if (TaskRow(item, category, kurinLine) is { } task)
                {
                    rows.Add(task);
                }
                continue;
            }

            var summary = own ? item.Title : ScheduleTitle(item, groupNames);
            foreach (var occurrence in item.Occurrences)
            {
                rows.Add(new IcsEventModel(
                    Uid: occurrence.OccurrenceKey is { } at ? $"{item.AgendaItemKey:N}-{at:yyyyMMdd'T'HHmmss'Z'}@{UidDomain}" : $"{item.AgendaItemKey:N}@{UidDomain}",
                    StartUtc: occurrence.StartUtc,
                    EndUtc: EndOf(item, occurrence, category),
                    IsAllDay: item.IsAllDay,
                    Summary: summary,
                    Description: Describe(item, kurinKey, occurrence.Answer, kurinLine),
                    Location: item.Location,
                    Category: category?.Name,
                    StampUtc: item.UpdatedDate));
            }
        }

        return rows;
    }

    private static bool IsOwn(AgendaViewerItemModel item) => item.IsAddressedToViewer || item.IsByViewer;

    /// <summary>A dated task the person still has to do, as an all-day event on its due day.</summary>
    private IcsEventModel? TaskRow(AgendaViewerItemModel item, AgendaCategorySummaryModel? category, string? kurinLine)
    {
        if (item.ViewerStatus is null or AgendaItemStatus.Done
            || (item.EndUtc ?? item.StartUtc) is not { } due)
        {
            return null;
        }

        return new IcsEventModel(
            Uid: $"{item.AgendaItemKey:N}@{UidDomain}",
            StartUtc: due.Date,
            EndUtc: due.Date,
            IsAllDay: true,
            Summary: $"Задача: {item.Title}",
            Description: Describe(item, item.KurinKey, null, kurinLine),
            Location: item.Location,
            Category: category?.Name,
            StampUtc: item.UpdatedDate);
    }

    /// <summary>The same naming as the web calendar: six «Сходини» on one day say nothing.</summary>
    private static string ScheduleTitle(AgendaViewerItemModel item, IReadOnlyDictionary<Guid, string> groupNames)
    {
        var groups = item.GroupTargetKeys
            .Select(groupKey => groupNames.GetValueOrDefault(groupKey))
            .OfType<string>()
            .ToList();
        if (groups.Count == 0 || item.Title.Contains(groups[0], StringComparison.Ordinal))
        {
            return item.Title;
        }

        var more = groups.Count > 1 ? $" +{groups.Count - 1}" : string.Empty;
        return $"{groups[0]}{more} · {item.Title}";
    }

    private static DateTime EndOf(AgendaViewerItemModel item, AgendaViewerOccurrenceModel occurrence, AgendaCategorySummaryModel? category)
    {
        if (item.IsAllDay)
        {
            return occurrence.EndUtc ?? occurrence.StartUtc;
        }

        return occurrence.EndUtc is { } end && end > occurrence.StartUtc
            ? end
            : occurrence.StartUtc.AddMinutes(category?.DefaultDurationMinutes ?? DefaultDurationMinutes);
    }

    private string Describe(AgendaViewerItemModel item, Guid kurinKey, AgendaResponseStatus? answer, string? kurinLine)
    {
        var lines = new List<string>();
        if (!string.IsNullOrWhiteSpace(item.Description))
        {
            lines.Add(item.Description.Trim());
            lines.Add(string.Empty);
        }
        if (answer is { } given)
        {
            lines.Add($"Твоя відповідь: {AnswerLabel(given)}");
        }
        if (kurinLine is not null)
        {
            lines.Add(kurinLine);
        }
        lines.Add($"Відкрити в Лілейці: {_siteUrl}{AgendaLinkRules.For(item.Kind, kurinKey)}");
        return string.Join('\n', lines);
    }

    private static string AnswerLabel(AgendaResponseStatus status) => status switch
    {
        AgendaResponseStatus.Going => "Іду",
        AgendaResponseStatus.Maybe => "Можливо",
        _ => "Не йду"
    };

    /// <summary>
    /// One all-day notice a week from the day the link went off, for as long as the link is kept: one
    /// is easy to miss in a busy week, and the notice must still be there when the person next looks.
    /// </summary>
    private IEnumerable<IcsEventModel> Notice(Guid feedKey, DateTime offSinceUtc, CalendarFeedRevokeReason? reason, DateTime now)
    {
        var first = offSinceUtc.Date;
        var last = first + NoticeWindow;
        var description =
            $"Посилання, за яким цей календар брав події з Лілейки, вимкнено: {ReasonText(reason)}. Нові події сюди більше не приходять.\n\n" +
            $"Створи нове посилання в Лілейці (Налаштування → Календар у Google, Apple, Outlook), додай його в календар, а цю підписку видали.\n\n" +
            $"{_siteUrl}{AgendaLinkRules.SettingsRoute}";

        for (var day = first; day <= last; day = day.AddDays(7))
        {
            if (day < now.Date.AddDays(-7))
            {
                continue;
            }

            yield return new IcsEventModel(
                Uid: $"calendar-off-{feedKey:N}-{day:yyyyMMdd}@{UidDomain}",
                StartUtc: day,
                EndUtc: day,
                IsAllDay: true,
                Summary: "Посилання на календар Лілейки вимкнено",
                Description: description,
                Location: null,
                Category: null,
                StampUtc: offSinceUtc);
        }
    }

    private static string ReasonText(CalendarFeedRevokeReason? reason) => reason switch
    {
        CalendarFeedRevokeReason.Reissued => "його замінило нове посилання",
        CalendarFeedRevokeReason.Disabled => "його вимкнули в налаштуваннях",
        CalendarFeedRevokeReason.Suspended => "акаунт призупинено",
        _ => "після зміни пароля, пошти чи двофакторного входу"
    };

    private static ServiceResult<CalendarFeedFileModel> File(string content) =>
        new(ResultType.Success, new CalendarFeedFileModel(content));

    private static ServiceResult<CalendarFeedFileModel> NotFound() =>
        ServiceResult<CalendarFeedFileModel>.Failure(ResultType.NotFound, AgendaErrors.CalendarFeedNotFound, "No such calendar link.");
}
