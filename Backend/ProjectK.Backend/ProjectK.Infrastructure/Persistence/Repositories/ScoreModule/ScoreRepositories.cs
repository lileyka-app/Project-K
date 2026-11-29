using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Entities.ScoreModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.ScoreModule;

public class KurinScoreSettingsRepository : BaseEntityRepository<KurinScoreSettings>, IKurinScoreSettingsRepository
{
    public KurinScoreSettingsRepository(AppDbContext context) : base(context)
    {
    }

    public Task<KurinScoreSettings?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.KurinKey == kurinKey, cancellationToken);
}

public class KvBookCriterionRepository : BaseEntityRepository<KvBookCriterion>, IKvBookCriterionRepository
{
    public KvBookCriterionRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<KvBookCriterion>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);
}

public class KvBookEntryRepository : BaseEntityRepository<KvBookEntry>, IKvBookEntryRepository
{
    public KvBookEntryRepository(AppDbContext context) : base(context)
    {
    }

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

public class ScoreAttendanceRateRepository : BaseEntityRepository<ScoreAttendanceRate>, IScoreAttendanceRateRepository
{
    public ScoreAttendanceRateRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ScoreAttendanceRate>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .ToListAsync(cancellationToken);
}

public class ScoreAttendanceRepository : BaseEntityRepository<ScoreAttendance>, IScoreAttendanceRepository
{
    public ScoreAttendanceRepository(AppDbContext context) : base(context)
    {
    }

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

public class ScoreEntryRepository : BaseEntityRepository<ScoreEntry>, IScoreEntryRepository
{
    public ScoreEntryRepository(AppDbContext context) : base(context)
    {
    }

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

public class ScoreGroupMoveRepository : BaseEntityRepository<ScoreGroupMove>, IScoreGroupMoveRepository
{
    public ScoreGroupMoveRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ScoreGroupMove>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.MovedAtUtc)
            .ToListAsync(cancellationToken);
}

public class ScoreHistoryRepository : BaseEntityRepository<ScoreHistory>, IScoreHistoryRepository
{
    public ScoreHistoryRepository(AppDbContext context) : base(context)
    {
    }


    /// <summary>The trail is append-only.</summary>
    public override void Delete(ScoreHistory entity, CancellationToken cancellationToken = default)
        => throw new InvalidOperationException("The score trail is never deleted from.");
}

public class ScoreItemRepository : BaseEntityRepository<ScoreItem>, IScoreItemRepository
{
    public ScoreItemRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ScoreItem>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);
}

public class ScoreNotHeldOccurrenceRepository : BaseEntityRepository<ScoreNotHeldOccurrence>, IScoreNotHeldOccurrenceRepository
{
    public ScoreNotHeldOccurrenceRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ScoreNotHeldOccurrence>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .ToListAsync(cancellationToken);

    public Task<ScoreNotHeldOccurrence?> FindAsync(Guid agendaItemKey, DateTime occurrenceStartUtc, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(e => e.AgendaItemKey == agendaItemKey && e.OccurrenceStartUtc == occurrenceStartUtc, cancellationToken);
}

public class ScoreRuleRepository : BaseEntityRepository<ScoreRule>, IScoreRuleRepository
{
    public ScoreRuleRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ScoreRule>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.Source).ThenBy(e => e.Variant).ThenBy(e => e.FromDate)
            .ToListAsync(cancellationToken);
}

public class ScoreStageRepository : BaseEntityRepository<ScoreStage>, IScoreStageRepository
{
    public ScoreStageRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ScoreStage>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await Set
            .AsNoTracking()
            .Where(e => e.KurinKey == kurinKey)
            .OrderBy(e => e.FromDate)
            .ToListAsync(cancellationToken);
}
