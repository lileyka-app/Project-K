using ProjectK.Common.Models.JournalModule;

namespace ProjectK.Common.Contracts.JournalModule;

/// <summary>
/// The kurin's journal of who did what. A handler records its action <b>before</b> its own
/// <c>SaveChangesAsync</c>: the entry rides on that save, so the change and its entry are committed
/// together or not at all. Recording after the save would need a second one, and a change that
/// succeeded could then go unrecorded.
/// </summary>
public interface IJournalModule
{
    /// <summary>Adds an entry to the request's pending changes. Writes nothing on its own.</summary>
    Task RecordAsync(KurinJournalEntryModel record, CancellationToken cancellationToken = default);
}
