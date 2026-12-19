using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>
/// Every write to the third probe: what it checks first (the right probe and the right person), the file it
/// creates on whichever write needs it first, and the journal line for the camp's certificate.
/// </summary>
internal sealed class ProbeProjectWriteService(
    IProbesAndBadgesAccessService access,
    IUnitOfWork unitOfWork,
    IJournalModule journal,
    IProbeCatalogService probes)
{
    /// <summary>The refusal, or null when the write may go ahead.</summary>
    public async Task<ServiceResult<T>?> RefuseAsync<T>(
        Guid memberKey,
        string probeId,
        CancellationToken cancellationToken,
        Func<IProbesAndBadgesAccessService, Task<bool>>? right = null)
    {
        if (!await access.IsProjectProbeAsync(memberKey, probeId, cancellationToken))
        {
            return ServiceResult.BadRequest(
                ProbesAndBadgesErrors.NotProjectProbe, "Only the third probe of the person's line has projects.");
        }

        var allowed = right is null
            ? await access.CanEditAsync(memberKey, cancellationToken)
            : await right(access);
        if (allowed)
        {
            return null;
        }
        return ServiceResult.Forbidden(ProbesAndBadgesErrors.ProbeProjectEditNotAllowed, "The third probe of this person is not yours to change.");
    }

    public async Task<ThirdProbeFile> GetOrAddFileAsync(Guid memberKey, string probeId, CancellationToken cancellationToken)
    {
        if (await unitOfWork.ProbeProjects.GetFileAsync(memberKey, probeId, cancellationToken) is { } file)
        {
            return file;
        }

        file = new ThirdProbeFile { MemberKey = memberKey, ProbeId = probeId };
        unitOfWork.ProbeProjects.AddFile(file);
        return file;
    }

    /// <summary>Records <paramref name="action"/> on the third probe's file, under the probe's catalogue name.</summary>
    public Task RecordCertificateAsync(string action, ThirdProbeFile file, Guid memberKey, string probeId, CancellationToken cancellationToken) =>
        journal.RecordAsync(
            new KurinJournalEntryModel(JournalArea.Probe, action, file.ThirdProbeFileKey, ProgressJournalRules.Probe(probes.GetGroupedProbeById(probeId), probeId), memberKey),
            cancellationToken);
}
