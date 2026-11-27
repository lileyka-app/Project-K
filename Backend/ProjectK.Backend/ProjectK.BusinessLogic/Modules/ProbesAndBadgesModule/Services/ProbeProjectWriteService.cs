using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>
/// Every write to the third probe: what it checks first (the right probe and the right person), the file it
/// creates on whichever write needs it first, and the journal line for the camp's certificate.
/// </summary>
internal sealed class ProbeProjectWriteService
{
    private readonly IProbesAndBadgesPermissionService _access;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJournalModule _journal;
    private readonly IProbeCatalogService _probes;

    public ProbeProjectWriteService(
        IProbesAndBadgesPermissionService access,
        IUnitOfWork unitOfWork,
        IJournalModule journal,
        IProbeCatalogService probes)
    {
        _access = access;
        _unitOfWork = unitOfWork;
        _journal = journal;
        _probes = probes;
    }

    /// <summary>The refusal, or null when the write may go ahead.</summary>
    public async Task<ServiceResult<T>?> RefuseAsync<T>(
        Guid memberKey,
        string probeId,
        CancellationToken cancellationToken,
        Func<IProbesAndBadgesPermissionService, Task<bool>>? right = null)
    {
        if (!await _access.IsProjectProbeAsync(memberKey, probeId, cancellationToken))
        {
            return ServiceResult<T>.Failure(
                ResultType.BadRequest, ProbesAndBadgesErrors.NotProjectProbe, "Only the third probe of the person's line has projects.");
        }

        var allowed = right is null
            ? await _access.CanEditAsync(memberKey, cancellationToken)
            : await right(_access);
        return allowed ? null : ServiceResult<T>.Failure(ResultType.Forbidden, ProbesAndBadgesErrors.ProbeProjectEditNotAllowed, "The third probe of this person is not yours to change.");
    }

    public async Task<ThirdProbeFile> GetOrAddFileAsync(Guid memberKey, string probeId, CancellationToken cancellationToken)
    {
        if (await _unitOfWork.ProbeProjects.GetFileAsync(memberKey, probeId, cancellationToken) is { } file)
        {
            return file;
        }

        file = new ThirdProbeFile { MemberKey = memberKey, ProbeId = probeId };
        _unitOfWork.ProbeProjects.AddFile(file);
        return file;
    }

    /// <summary>Records <paramref name="action"/> on the third probe's file, under the probe's catalogue name.</summary>
    public Task RecordCertificateAsync(string action, ThirdProbeFile file, Guid memberKey, string probeId, CancellationToken cancellationToken) =>
        _journal.RecordAsync(
            new KurinJournalEntryModel(JournalArea.Probe, action, file.ThirdProbeFileKey, ProgressJournalRules.Probe(_probes.GetGroupedProbeById(probeId), probeId), memberKey),
            cancellationToken);
}
