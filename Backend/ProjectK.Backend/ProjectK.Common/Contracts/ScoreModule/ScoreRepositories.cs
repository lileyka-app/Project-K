using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.Common.Contracts.ScoreModule;

public interface IKurinScoreSettingsRepository : IBaseEntityRepository<KurinScoreSettings>
{
    /// <summary>The kurin's settings, tracked — or null while it still scores the default way.</summary>
    Task<KurinScoreSettings?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IKvBookCriterionRepository : IBaseEntityRepository<KvBookCriterion>
{
    /// <summary>The КВ's list, archived ones too, untracked.</summary>
    Task<IReadOnlyList<KvBookCriterion>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IKvBookEntryRepository : IBaseEntityRepository<KvBookEntry>
{
    /// <summary>Every entry in the kurin that has not been deleted, untracked.</summary>
    Task<IReadOnlyList<KvBookEntry>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IScoreAttendanceRateRepository : IBaseEntityRepository<ScoreAttendanceRate>
{
    /// <summary>What each group of events and each event is worth in the kurin, untracked.</summary>
    Task<IReadOnlyList<ScoreAttendanceRate>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IScoreAttendanceRepository : IBaseEntityRepository<ScoreAttendance>
{
    /// <summary>Every mark still standing in the kurin, untracked.</summary>
    Task<IReadOnlyList<ScoreAttendance>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The mark standing for that person at that occurrence, tracked — or null.</summary>
    Task<ScoreAttendance?> GetStandingAsync(Guid membershipKey, Guid agendaItemKey, DateTime occurrenceStartUtc, CancellationToken cancellationToken = default);

    /// <summary>Whether anyone's mark stands at that occurrence.</summary>
    Task<bool> AnyAtOccurrenceAsync(Guid agendaItemKey, DateTime occurrenceStartUtc, CancellationToken cancellationToken = default);
}

public interface IScoreEntryRepository : IBaseEntityRepository<ScoreEntry>
{
    /// <summary>Every entry in the kurin that has not been deleted, untracked.</summary>
    Task<IReadOnlyList<ScoreEntry>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IScoreGroupMoveRepository : IBaseEntityRepository<ScoreGroupMove>
{
    /// <summary>Every move between гуртки in the kurin, earliest first, untracked.</summary>
    Task<IReadOnlyList<ScoreGroupMove>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IScoreHistoryRepository : IBaseEntityRepository<ScoreHistory>;

public interface IScoreItemRepository : IBaseEntityRepository<ScoreItem>
{
    /// <summary>The kurin's list of positions, archived ones too, untracked.</summary>
    Task<IReadOnlyList<ScoreItem>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IScoreNotHeldOccurrenceRepository : IBaseEntityRepository<ScoreNotHeldOccurrence>
{
    /// <summary>Every occurrence in the kurin said not to have taken place, untracked.</summary>
    Task<IReadOnlyList<ScoreNotHeldOccurrence>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The one standing for that occurrence, tracked — or null.</summary>
    Task<ScoreNotHeldOccurrence?> FindAsync(Guid agendaItemKey, DateTime occurrenceStartUtc, CancellationToken cancellationToken = default);
}

public interface IScoreRuleRepository : IBaseEntityRepository<ScoreRule>
{
    /// <summary>Every rule the kurin has had, oldest first within a source, untracked.</summary>
    Task<IReadOnlyList<ScoreRule>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IScoreStageRepository : IBaseEntityRepository<ScoreStage>
{
    /// <summary>The kurin's stages, earliest first, untracked.</summary>
    Task<IReadOnlyList<ScoreStage>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}
