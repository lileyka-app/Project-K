using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>Which edition of the probe programme a person's гурток walks, for the probes module.</summary>
internal interface IGroupProbeEditionService
{
    /// <summary>
    /// The edition chosen by the гурток the person currently stands in within that kurin; null for
    /// the unnamed edition, and when they stand in no гурток.
    /// </summary>
    Task<string?> ForMemberAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
internal sealed class GroupProbeEditionService : IGroupProbeEditionService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMembershipService _memberships;

    public GroupProbeEditionService(IUnitOfWork unitOfWork, IMembershipService memberships)
    {
        _unitOfWork = unitOfWork;
        _memberships = memberships;
    }

    public async Task<string?> ForMemberAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var membership = (await _memberships.GetForMemberAsync(memberKey, cancellationToken))
            .FirstOrDefault(record => record.KurinKey == kurinKey && record.IsCurrent);
        if (membership?.GroupKey is not { } groupKey)
        {
            return null;
        }

        var group = await _unitOfWork.Groups.GetByKeyAsync(groupKey, cancellationToken);
        return group?.ProbeEdition;
    }
}
