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
internal sealed class GroupProbeEditionService(
    IUnitOfWork unitOfWork,
    IMembershipService memberships)
    : IGroupProbeEditionService
{
    public async Task<string?> ForMemberAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var membership = (await memberships.GetForMemberAsync(memberKey, cancellationToken))
            .FirstOrDefault(record => record.KurinKey == kurinKey && record.IsCurrent);
        if (membership?.GroupKey is not { } groupKey)
        {
            return null;
        }

        var group = await unitOfWork.Groups.GetByKeyAsync(groupKey, cancellationToken);
        return group?.ProbeEdition;
    }
}
