using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Entities.JournalModule;
using ProjectK.Common.Models.JournalModule;

namespace ProjectK.Infrastructure.Persistence.Repositories.JournalModule;

/// <summary>
/// Tracks an entry on the request's <see cref="AppDbContext"/> — the same instance every unit of
/// work of the request saves through — and leaves the saving to the handler.
/// </summary>
public sealed class KurinJournalEntryRepository(AppDbContext context) : IKurinJournalEntryRepository
{
    public void Add(KurinJournalEntry entry) => context.KurinJournalEntries.Add(entry);
}

public sealed class KurinJournalRepository(AppDbContext context) : IKurinJournalRepository
{
    public async Task<IReadOnlyList<KurinJournalEntry>> ReadAsync(
        KurinJournalFilterModel filter,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var query = context.KurinJournalEntries
            .AsNoTracking()
            .Where(entry => entry.KurinKey == filter.KurinKey);

        if (filter.Area is { } area)
        {
            query = query.Where(entry => entry.Area == area);
        }

        if (filter.MemberKey is { } memberKey)
        {
            query = query.Where(entry => entry.SubjectMemberKey == memberKey);
        }

        if (filter.ActorUserKey is { } actorUserKey)
        {
            query = query.Where(entry => entry.ActorUserKey == actorUserKey);
        }

        if (filter.FromUtc is { } fromUtc)
        {
            query = query.Where(entry => entry.OccurredAtUtc >= fromUtc);
        }

        if (filter.ToUtc is { } toUtc)
        {
            query = query.Where(entry => entry.OccurredAtUtc < toUtc);
        }

        if (filter.Visibility is { } visibility)
        {
            var groupKeys = visibility.GroupKeys.ToList();
            var ownMemberKey = visibility.OwnMemberKey;
            query = query.Where(entry =>
                (entry.SubjectGroupKey != null && groupKeys.Contains(entry.SubjectGroupKey.Value))
                || (ownMemberKey != null && entry.SubjectMemberKey == ownMemberKey));
        }

        return await query
            .OrderByDescending(entry => entry.OccurredAtUtc)
            .ThenByDescending(entry => entry.KurinJournalEntryKey)
            .Skip(Math.Max(0, skip))
            .Take(Math.Max(0, take))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<KurinJournalEntry>> GetForSubjectsAsync(
        IReadOnlyCollection<Guid> subjectKeys,
        CancellationToken cancellationToken = default)
    {
        if (subjectKeys.Count == 0)
        {
            return [];
        }

        var keys = subjectKeys.Distinct().ToList();
        return await context.KurinJournalEntries
            .AsNoTracking()
            .Where(entry => keys.Contains(entry.SubjectKey))
            .OrderBy(entry => entry.OccurredAtUtc)
            .ThenBy(entry => entry.KurinJournalEntryKey)
            .ToListAsync(cancellationToken);
    }
}
