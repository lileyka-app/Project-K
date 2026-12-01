using System.Globalization;
using MediatR;
using ProjectK.BusinessLogic.Modules.MemberModule.Features.Member;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.MemberModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Life;

/// <summary>The caller's own life story as a PDF. <paramref name="TimeZone"/> is the reader's IANA zone.</summary>
public sealed record ExportMyLifePdfQuery(string? TimeZone) : IRequest<ServiceResult<LifeStoryPdfModel>>;

/// <summary>
/// Reads the person's dossier — memberships, offices, ступені, відзначення, проби and вмілості — and
/// what they wrote themself, and lays it out oldest first. The dossier is the same one a card reads;
/// for its own owner it hides nothing.
/// </summary>
internal sealed class ExportMyLifePdfQueryHandler : IRequestHandler<ExportMyLifePdfQuery, ServiceResult<LifeStoryPdfModel>>
{
    private static readonly IReadOnlyCollection<string> Folders =
    [
        MemberDossierFolderRules.Memberships, MemberDossierFolderRules.Offices, MemberDossierFolderRules.Levels,
        MemberDossierFolderRules.Awards, MemberDossierFolderRules.Progress
    ];

    private readonly ICurrentMember _owner;
    private readonly ISender _sender;
    private readonly IUnitOfWork _members;
    private readonly IKurinModule _kurin;
    private readonly IAwardsCatalogService _honours;
    private readonly IProbesAndBadgesModule _probesAndBadges;
    private readonly ILifeStoryPdfService _renderer;
    private readonly TimeProvider _time;

    public ExportMyLifePdfQueryHandler(
        ICurrentMember owner,
        ISender sender,
        IUnitOfWork members,
        IKurinModule kurins,
        IAwardsCatalogService honours,
        IProbesAndBadgesModule probesAndBadges,
        ILifeStoryPdfService renderer,
        TimeProvider time)
    {
        _owner = owner;
        _sender = sender;
        _members = members;
        _kurin = kurins;
        _honours = honours;
        _probesAndBadges = probesAndBadges;
        _renderer = renderer;
        _time = time;
    }

    public async Task<ServiceResult<LifeStoryPdfModel>> Handle(ExportMyLifePdfQuery request, CancellationToken cancellationToken)
    {
        if (await _owner.MemberKeyAsync(cancellationToken) is not { } memberKey)
        {
            return ServiceResult<LifeStoryPdfModel>.Failure(ResultType.Forbidden, MemberErrors.NoOwnCard, "No person stands behind this account.");
        }

        var dossier = await _sender.Send(new GetMemberDossierQuery(memberKey, Folders), cancellationToken);
        if (dossier.Type != ResultType.Success || dossier.Data is not { } box)
        {
            return ServiceResult<LifeStoryPdfModel>.Failure(
                dossier.Type == ResultType.Success ? ResultType.NotFound : dossier.Type,
                dossier.ErrorCode ?? MemberErrors.MemberNotFound,
                dossier.ErrorMessage ?? "Your record could not be read.");
        }

        var memberships = box.Memberships ?? [];
        var entries = await _members.MemberLifeEntries.GetForMemberAsync(memberKey, cancellationToken);
        var roleNames = await RoleNamesAsync(box.Offices ?? [], cancellationToken);

        var sections = new List<LifeStorySectionModel>
        {
            new("Членства", memberships.OrderBy(m => m.JoinedAtUtc).Select(MembershipRow).ToList()),
            new("Ступені", LevelRows(box.Levels ?? [])),
            new("Ролі", (box.Offices ?? []).OrderBy(o => o.StartDate).Select(o => OfficeRow(o, memberships, roleNames)).ToList()),
            new("Відзначення", (box.Awards ?? [])
                .Where(a => a.Status == BadgeProgressStatus.Confirmed)
                .OrderBy(a => a.DateAcquired)
                .Select(AwardRow).ToList()),
            new("Проби", (box.Progress?.Probes ?? [])
                .Where(p => p.Status is ProbeProgressStatus.Completed or ProbeProgressStatus.Verified)
                .OrderBy(p => p.VerifiedAtUtc ?? p.CompletedAtUtc)
                .Select(ProbeRow).ToList()),
            new("Вмілості", (box.Progress?.Badges ?? [])
                .Where(b => b.Status == BadgeProgressStatus.Confirmed)
                .OrderBy(b => b.ReviewedAtUtc)
                .Select(BadgeRow).ToList()),
            new("Вишколи", entries.Where(e => e.Kind == LifeEntryKind.Training).Select(EntryRow).ToList()),
            new("Табори", entries.Where(e => e.Kind == LifeEntryKind.Camp).Select(EntryRow).ToList()),
            new("Заходи", entries.Where(e => e.Kind == LifeEntryKind.Event).Select(EntryRow).ToList())
        };

        var profile = box.Profile;
        var fullName = NameRules.Full(profile.FirstName, profile.MiddleName, profile.LastName);
        var now = _time.GetUtcNow();
        var story = new LifeStoryDataModel(fullName, now.UtcDateTime, sections.Where(s => s.Rows.Count > 0).ToList());

        var bytes = _renderer.Render(story, request.TimeZone);
        return new ServiceResult<LifeStoryPdfModel>(ResultType.Success, new LifeStoryPdfModel(bytes, $"zhyttiepys-{now:yyyyMMdd}.pdf"));
    }

    /// <summary>Each kurin's own names for its roles, for the kurins the person held one in.</summary>
    private async Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<OfficeRole, string>>> RoleNamesAsync(
        IEnumerable<OfficeDto> offices, CancellationToken cancellationToken)
    {
        var names = new Dictionary<Guid, IReadOnlyDictionary<OfficeRole, string>>();
        foreach (var kurinKey in offices.Select(o => o.KurinKey).OfType<Guid>().Distinct())
        {
            if (await _kurin.GetRoleNamesAsync(kurinKey, cancellationToken) is { } own)
            {
                names[kurinKey] = own;
            }
        }

        return names;
    }

    private static LifeStoryRowModel MembershipRow(MembershipDto membership)
    {
        var detail = new[]
        {
            membership.GroupName is { } group ? $"гурток {group}" : null,
            membership.Kind == MembershipKind.Staff ? "виховний склад" : null
        }.Where(part => part is not null);

        return new LifeStoryRowModel(
            Period(DateOnly.FromDateTime(membership.JoinedAtUtc), membership.LeftAtUtc is { } left ? DateOnly.FromDateTime(left) : null, open: true),
            KurinName(membership),
            Join(detail));
    }

    private List<LifeStoryRowModel> LevelRows(IEnumerable<PlastLevelHistoryDto> levels)
    {
        var counted = levels.Where(l => !l.AwaitsConfirmation).OrderBy(l => l.DateAchieved).ToList();
        var skob = PlastLevelRules.CarriedSkob(counted.Select(l => l.PlastLevel));
        return counted.Select(level => LevelRow(level, skob)).ToList();
    }

    private LifeStoryRowModel LevelRow(PlastLevelHistoryDto level, PlastLevel? carriedSkob)
    {
        // The day of joining has no ступінь of its own to name; the card calls it the same.
        var title = level.PlastLevel == PlastLevel.Entry ? "Вступ до Пласту"
            : level.CatalogId is { } id && _honours.GetById(id) is { } honour ? honour.Title
            : PlastLevelRules.Of(level.PlastLevel);
        if (level.PlastLevel == PlastLevel.Starshoplastun && carriedSkob is { } skob)
        {
            title = $"{title} {PlastLevelRules.CarriedSkobName(skob, level.IsPlastunka)}";
        }

        return new LifeStoryRowModel(Day(level.DateAchieved), title, KurinUladRules.Label(PlastLevelRules.BranchOf(level.PlastLevel)));
    }

    private static LifeStoryRowModel OfficeRow(
        OfficeDto office,
        IReadOnlyCollection<MembershipDto> memberships,
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<OfficeRole, string>> roleNames)
    {
        var role = office.KurinKey is { } key && roleNames.TryGetValue(key, out var names) && names.TryGetValue(office.Role, out var own)
            ? own
            : KurinReportRules.LeadershipRole(office.Role);
        var kurin = memberships.FirstOrDefault(m => m.KurinKey == office.KurinKey) is { } membership ? KurinName(membership) : null;
        var where = Join([kurin, office.GroupName is { } group ? $"гурток {group}" : null]);
        return new LifeStoryRowModel(Period(office.StartDate, office.EndDate, open: true), role, where);
    }

    private LifeStoryRowModel AwardRow(MemberAwardDto award)
    {
        var title = KurinReportRules.Award(award.Level, award.CatalogId, id => _honours.GetById(id)?.Title);
        var line = award.Level is null ? "УСП/УПС" : "УПЮ";
        return new LifeStoryRowModel(Day(DateOnly.FromDateTime(award.DateAcquired)), title, Join([line, award.Note]));
    }

    private LifeStoryRowModel ProbeRow(ProbeProgressSummaryDto probe)
    {
        var title = _probesAndBadges.GetGroupedProbeById(probe.ProbeId)?.Title is { Length: > 0 } named ? named : probe.ProbeId;
        var at = probe.VerifiedAtUtc ?? probe.CompletedAtUtc;
        return new LifeStoryRowModel(at is { } date ? Day(DateOnly.FromDateTime(date)) : "без дати", title,
            probe.Status == ProbeProgressStatus.Verified ? "підтверджено" : "підписано");
    }

    private LifeStoryRowModel BadgeRow(BadgeProgressSummaryDto badge)
    {
        var title = _probesAndBadges.GetBadgeById(badge.BadgeId)?.Title ?? badge.BadgeId;
        return new LifeStoryRowModel(badge.ReviewedAtUtc is { } date ? Day(DateOnly.FromDateTime(date)) : "без дати", title, null);
    }

    private static LifeStoryRowModel EntryRow(ProjectK.Common.Entities.MemberModule.MemberLifeEntry entry)
    {
        var what = entry.Kind == LifeEntryKind.Training ? TrainingName(entry.Course, entry.Title, entry.Number) : entry.Title ?? "-";
        var detail = Join([
            entry.Place,
            entry.Commandant is { } commandant ? $"комендант: {commandant}" : null,
            entry.Role
        ]);
        return new LifeStoryRowModel(Period(entry.StartDate, entry.EndDate, open: false), what, detail);
    }

    /// <summary>«12-й КВЗ», «ЛШ», or the name the person gave a course the list does not know.</summary>
    public static string TrainingName(TrainingCourse? course, string? title, int? number)
    {
        var name = course switch
        {
            TrainingCourse.Kvdch => "КВДЧ",
            TrainingCourse.Kvv => "КВВ",
            TrainingCourse.Rov => "РОВ",
            TrainingCourse.Kvz => "КВЗ",
            TrainingCourse.LisovaShkola => "ЛШ",
            TrainingCourse.ShkolaBulavnykh => "ШБ",
            _ => title ?? "Вишкіл"
        };
        return number is { } n ? $"{n}-й {name}" : name;
    }

    /// <summary>A senior kurin by its name and гілки, an УПЮ one by its number and patron.</summary>
    private static string KurinName(MembershipDto membership)
    {
        if (KurinUladRules.IsSenior(membership.Branch))
        {
            var branches = KurinUladRules.DescribeSenior(membership.Numbering);
            return membership.KurinNamedAfter is { } name ? $"«{name}» · {branches}" : branches;
        }

        var kurin = membership.KurinNumber is { } number ? $"Курінь ч. {number}" : "Підготовчий курінь";
        return membership.KurinNamedAfter is { } patron ? $"{kurin} ім. {patron}" : kurin;
    }

    private static string Day(DateOnly date) => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    /// <summary>«01.09.2015 – 31.08.2021»; an open stretch runs «– дотепер», a one-day one is just the day.</summary>
    private static string Period(DateOnly from, DateOnly? to, bool open)
        => to is { } end
            ? end == from ? Day(from) : $"{Day(from)} – {Day(end)}"
            : open ? $"{Day(from)} – дотепер" : Day(from);

    private static string? Join(IEnumerable<string?> parts)
    {
        var kept = parts.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        return kept.Count == 0 ? null : string.Join(" · ", kept);
    }
}

/// <summary>The вишколи, табори and заходи the person wrote into their life story.</summary>
public sealed record GetMyLifeEntriesQuery : IRequest<ServiceResult<IReadOnlyList<MemberLifeEntryDto>>>;

internal sealed class GetMyLifeEntriesQueryHandler : IRequestHandler<GetMyLifeEntriesQuery, ServiceResult<IReadOnlyList<MemberLifeEntryDto>>>
{
    private readonly ICurrentMember _owner;
    private readonly IUnitOfWork _unitOfWork;

    public GetMyLifeEntriesQueryHandler(ICurrentMember owner, IUnitOfWork unitOfWork)
    {
        _owner = owner;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<IReadOnlyList<MemberLifeEntryDto>>> Handle(GetMyLifeEntriesQuery request, CancellationToken cancellationToken)
    {
        if (await _owner.MemberKeyAsync(cancellationToken) is not { } memberKey)
        {
            return ServiceResult<IReadOnlyList<MemberLifeEntryDto>>.Failure(ResultType.Forbidden, MemberErrors.NoOwnCard, "No person stands behind this account.");
        }

        var entries = await _unitOfWork.MemberLifeEntries.GetForMemberAsync(memberKey, cancellationToken);
        return new ServiceResult<IReadOnlyList<MemberLifeEntryDto>>(ResultType.Success, entries.Select(LifeMapping.ToDto).ToList());
    }
}
