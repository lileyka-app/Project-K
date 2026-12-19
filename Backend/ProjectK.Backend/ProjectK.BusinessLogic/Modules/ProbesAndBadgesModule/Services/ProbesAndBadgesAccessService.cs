using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>
/// The probes and вмілості module's rights: who may write a third-probe project, and which probe has
/// projects at all.
/// <para>
/// Writing is for the person themself — it is their project — and for whoever the kurin's
/// «Права й видимість» lets sign that person's probe (<see cref="KurinCapability.SignProbe"/>):
/// by default the Звʼязковий in the whole kurin and the впорядник in their own гурток. Someone
/// who may only read the probe reads the projects too, and nothing more.
/// </para>
/// </summary>
internal interface IProbesAndBadgesAccessService
{
    /// <summary>Whether <paramref name="probeId"/> stands at the third place of the person's line.</summary>
    Task<bool> IsProjectProbeAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default);

    Task<bool> CanEditAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirms the reflection, a project's start or its completion, and sets the stages:
    /// <see cref="KurinCapability.SignProbe"/>, never on one's own probe.
    /// </summary>
    Task<bool> CanSignAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>Takes such a confirmation back: <see cref="KurinCapability.UnsignProbe"/>, never on one's own probe.</summary>
    Task<bool> CanUnsignAsync(Guid memberKey, CancellationToken cancellationToken = default);
}

internal sealed class ProbesAndBadgesAccessService(
    IMemberProbeSequenceService memberProbeSequenceService,
    IMemberModule members,
    ICurrentUserContext currentUser,
    IIdentityModule access)
    : IProbesAndBadgesAccessService
{
    private readonly IMemberProbeSequenceService _line = memberProbeSequenceService;

    public async Task<bool> IsProjectProbeAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default)
    {
        var line = await _line.ForMemberAsync(memberKey, cancellationToken);
        return line.Any(probe => probe.Order == ProbeProjectRules.ProbeOrder
                                 && string.Equals(probe.Id, probeId, StringComparison.Ordinal));
    }

    public async Task<bool> CanEditAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        await IsSelfAsync(memberKey, cancellationToken)
        || (await access.CheckCapabilityAsync(KurinCapability.SignProbe, ResourceType.Member, memberKey, cancellationToken)).IsAllowed;

    // Nobody signs their own probe: the access service refuses SignProbe and UnsignProbe on one's own record.
    public async Task<bool> CanSignAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        (await access.CheckCapabilityAsync(KurinCapability.SignProbe, ResourceType.Member, memberKey, cancellationToken)).IsAllowed;

    public async Task<bool> CanUnsignAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        (await access.CheckCapabilityAsync(KurinCapability.UnsignProbe, ResourceType.Member, memberKey, cancellationToken)).IsAllowed;

    private async Task<bool> IsSelfAsync(Guid memberKey, CancellationToken cancellationToken) =>
        currentUser.UserId is { } userKey
        && await members.FindAccountKeyAsync(memberKey, cancellationToken) == userKey;
}
