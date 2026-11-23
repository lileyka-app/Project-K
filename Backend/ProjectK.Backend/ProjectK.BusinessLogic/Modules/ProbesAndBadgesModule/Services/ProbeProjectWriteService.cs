using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>What every write to the third probe checks first: the right probe, and the right person.</summary>
internal sealed class ProbeProjectWriteService
{
    private readonly IProbesAndBadgesAccessService _access;

    public ProbeProjectWriteService(IProbesAndBadgesAccessService access)
    {
        _access = access;
    }

    /// <summary>The refusal, or null when the write may go ahead.</summary>
    public async Task<ServiceResult<T>?> RefuseAsync<T>(
        Guid memberKey,
        string probeId,
        CancellationToken cancellationToken,
        Func<IProbesAndBadgesAccessService, Task<bool>>? right = null)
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
}
