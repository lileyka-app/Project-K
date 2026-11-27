using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>The journal line both посвідка handlers leave when the camp's certificate is attached or taken off.</summary>
internal sealed class CampCertificateService
{
    private readonly IJournalModule _journal;
    private readonly IProbeCatalogService _probes;

    public CampCertificateService(IJournalModule journal, IProbeCatalogService probes)
    {
        _journal = journal;
        _probes = probes;
    }

    /// <summary>Records <paramref name="action"/> on the third probe's file, under the probe's catalogue name.</summary>
    public Task RecordAsync(string action, ThirdProbeFile file, Guid memberKey, string probeId, CancellationToken cancellationToken) =>
        _journal.RecordAsync(
            new KurinJournalEntryModel(JournalArea.Probe, action, file.ThirdProbeFileKey, ProgressJournalRules.Probe(_probes.GetGroupedProbeById(probeId), probeId), memberKey),
            cancellationToken);
}
