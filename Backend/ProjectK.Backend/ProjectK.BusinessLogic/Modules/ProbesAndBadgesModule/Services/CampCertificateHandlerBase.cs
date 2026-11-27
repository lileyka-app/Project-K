using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>What both посвідка handlers share: their dependencies and the journal line.</summary>
internal abstract class CampCertificateHandlerBase
{
    protected static ServiceResult<ThirdProbeDto> StorageFull() =>
        ProbeProjectWriteRules.Refuse<ThirdProbeDto>(
            ProbesAndBadgesErrors.StorageFull, $"The third probe's files would take more than {ProbeProjectRules.MaxStoredBytes / (1024 * 1024)} MB.");

    protected CampCertificateHandlerBase(
        IUnitOfWork unitOfWork,
        IProbesAndBadgesAccessService access,
        IPhotoService photos,
        IJournalModule audit,
        IProbeCatalogService probes,
        IThirdProbeService reader)
    {
        UnitOfWork = unitOfWork;
        Access = access;
        Photos = photos;
        Audit = audit;
        Probes = probes;
        Reader = reader;
    }

    protected IUnitOfWork UnitOfWork { get; }
    protected IProbesAndBadgesAccessService Access { get; }
    protected IPhotoService Photos { get; }
    protected IJournalModule Audit { get; }
    protected IProbeCatalogService Probes { get; }
    protected IThirdProbeService Reader { get; }

    protected Task RecordAsync(string action, ThirdProbeFile file, Guid memberKey, string probeId, CancellationToken cancellationToken) =>
        Audit.RecordAsync(
            new KurinJournalEntryModel(JournalArea.Probe, action, file.ThirdProbeFileKey, ProgressJournalRules.Probe(Probes.GetGroupedProbeById(probeId), probeId), memberKey),
            cancellationToken);
}
