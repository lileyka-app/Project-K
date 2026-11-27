using ProjectK.Common.Entities.JournalModule;
using ProjectK.Common.Models.JournalModule;

namespace ProjectK.Common.Contracts.JournalModule;

/// <summary>Reads a kurin's journal. Filtering and paging happen in the database.</summary>
public interface IKurinJournalRepository
{
    /// <summary>The entries <paramref name="filter"/> selects, newest first, one page of them.</summary>
    Task<IReadOnlyList<KurinJournalEntry>> ReadAsync(
        KurinJournalFilterModel filter,
        int skip,
        int take,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Every entry about any of these records, oldest first, whatever kurin it was filed under. One
    /// query for a whole list, so a screen that shows the history of many records asks once.
    /// </summary>
    Task<IReadOnlyList<KurinJournalEntry>> GetForSubjectsAsync(
        IReadOnlyCollection<Guid> subjectKeys,
        CancellationToken cancellationToken = default);
}
