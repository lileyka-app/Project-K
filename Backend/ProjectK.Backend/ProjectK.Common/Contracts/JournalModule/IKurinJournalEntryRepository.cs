using ProjectK.Common.Entities.JournalModule;

namespace ProjectK.Common.Contracts.JournalModule;

/// <summary>
/// Puts a journal entry on the request's unit of work without saving it, so it commits with the
/// handler's own save. Used only by the journal itself; handlers go through <see cref="IJournalModule"/>.
/// </summary>
public interface IKurinJournalEntryRepository
{
    void Add(KurinJournalEntry entry);
}
