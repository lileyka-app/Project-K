using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.Infrastructure.Persistence.Repositories.ScoreModule;

public class KurinScoreSettingsRepository(
    AppDbContext context)
    : BaseEntityRepository<KurinScoreSettings>(context), IKurinScoreSettingsRepository
{
    public Task<KurinScoreSettings?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.KurinKey == kurinKey, cancellationToken);
}

public class KvBookCriterionRepository(
    AppDbContext context)
    : BaseEntityRepository<KvBookCriterion>(context), IKvBookCriterionRepository
{
    public async Task<IReadOnlyList<KvBookCriterion>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);
}

public class KvBookEntryRepository(
    AppDbContext context)
    : BaseEntityRepository<KvBookEntry>(context), IKvBookEntryRepository
{
    public async Task<IReadOnlyList<KvBookEntry>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey && e.DeletedAtUtc == null)
            .OrderBy(e => e.OccurredOn)
            .ThenBy(e => e.CreatedDate)
            .ToListAsync(cancellationToken);

    /// <summary>The КВ's book keeps its pages: deleting is a mark, made by the handler.</summary>
    public override void Delete(KvBookEntry entity, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("Private score entries are marked deleted, never removed.");
}

public class ScoreAttendanceRateRepository(
    AppDbContext context)
    : BaseEntityRepository<ScoreAttendanceRate>(context), IScoreAttendanceRateRepository
{
    public async Task<IReadOnlyList<ScoreAttendanceRate>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .ToListAsync(cancellationToken);
}

public class ScoreAttendanceRepository(
    AppDbContext context)
    : BaseEntityRepository<ScoreAttendance>(context), IScoreAttendanceRepository
{
    public async Task<IReadOnlyList<ScoreAttendance>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey && e.RemovedAtUtc == null)
            .OrderBy(e => e.OccurrenceStartUtc)
            .ToListAsync(cancellationToken);

    public Task<ScoreAttendance?> GetStandingAsync(Guid membershipKey, Guid agendaItemKey, DateTime occurrenceStartUtc, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(
            e => e.MembershipKey == membershipKey
                && e.AgendaItemKey == agendaItemKey
                && e.OccurrenceStartUtc == occurrenceStartUtc
                && e.RemovedAtUtc == null,
            cancellationToken);

    public Task<bool> AnyAtOccurrenceAsync(Guid agendaItemKey, DateTime occurrenceStartUtc, CancellationToken cancellationToken = default)
        => Set.AnyAsync(
            e => e.AgendaItemKey == agendaItemKey
                && e.OccurrenceStartUtc == occurrenceStartUtc
                && e.RemovedAtUtc == null,
            cancellationToken);

    /// <summary>A mark is taken off, never removed: the trail needs the row.</summary>
    public override void Delete(ScoreAttendance entity, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("Attendance is marked removed, never deleted.");
}

public class ScoreEntryRepository(
    AppDbContext context)
    : BaseEntityRepository<ScoreEntry>(context), IScoreEntryRepository
{
    public async Task<IReadOnlyList<ScoreEntry>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey && e.DeletedAtUtc == null)
            .OrderBy(e => e.OccurredOn)
            .ThenBy(e => e.CreatedDate)
            .ToListAsync(cancellationToken);

    /// <summary>Points are never removed: deleting is a mark, made by the handler.</summary>
    public override void Delete(ScoreEntry entity, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("Score entries are marked deleted, never removed.");
}

public class ScoreGroupMoveRepository(
    AppDbContext context)
    : BaseEntityRepository<ScoreGroupMove>(context), IScoreGroupMoveRepository
{
    public async Task<IReadOnlyList<ScoreGroupMove>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.MovedAtUtc)
            .ToListAsync(cancellationToken);
}

public class ScoreHistoryRepository(
    AppDbContext context)
    : BaseEntityRepository<ScoreHistory>(context), IScoreHistoryRepository
{
    /// <summary>The trail is append-only.</summary>
    public override void Delete(ScoreHistory entity, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("The score trail is never deleted from.");
}

public class ScoreItemRepository(AppDbContext context) : BaseEntityRepository<ScoreItem>(context), IScoreItemRepository
{
    public async Task<IReadOnlyList<ScoreItem>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);
}

public class ScoreNotHeldOccurrenceRepository(
    AppDbContext context)
    : BaseEntityRepository<ScoreNotHeldOccurrence>(context), IScoreNotHeldOccurrenceRepository
{
    public async Task<IReadOnlyList<ScoreNotHeldOccurrence>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .ToListAsync(cancellationToken);

    public Task<ScoreNotHeldOccurrence?> FindAsync(Guid agendaItemKey, DateTime occurrenceStartUtc, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.AgendaItemKey == agendaItemKey && e.OccurrenceStartUtc == occurrenceStartUtc, cancellationToken);
}

public class ScoreRuleRepository(AppDbContext context) : BaseEntityRepository<ScoreRule>(context), IScoreRuleRepository
{
    public async Task<IReadOnlyList<ScoreRule>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.Source).ThenBy(e => e.Variant).ThenBy(e => e.FromDate)
            .ToListAsync(cancellationToken);
}

public class ScoreStageRepository(
    AppDbContext context)
    : BaseEntityRepository<ScoreStage>(context), IScoreStageRepository
{
    public async Task<IReadOnlyList<ScoreStage>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.FromDate)
            .ToListAsync(cancellationToken);
}
