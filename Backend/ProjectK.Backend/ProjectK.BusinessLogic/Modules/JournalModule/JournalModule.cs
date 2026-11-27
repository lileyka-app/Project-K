using ProjectK.BusinessLogic.Modules.JournalModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Models.JournalModule;

namespace ProjectK.BusinessLogic.Modules.JournalModule;

/// <summary>The door of the kurin's journal: how every other module records what it did.</summary>
internal sealed class JournalModule : IJournalModule
{
    private readonly KurinJournalService _audit;

    public JournalModule(KurinJournalService audit)
    {
        _audit = audit;
    }

    public Task RecordAsync(KurinJournalEntryModel record, CancellationToken cancellationToken = default) =>
        _audit.RecordAsync(record, cancellationToken);
}
