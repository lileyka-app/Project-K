using ProjectK.BusinessLogic.Modules.JournalModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Models.JournalModule;

namespace ProjectK.BusinessLogic.Modules.JournalModule;

/// <summary>The door of the kurin's journal: how every other module records what it did.</summary>
internal sealed class JournalModule(KurinJournalService audit) : IJournalModule
{
    public Task RecordAsync(KurinJournalEntryModel record, CancellationToken cancellationToken = default) =>
        audit.RecordAsync(record, cancellationToken);
}
