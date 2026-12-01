using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.DuesModule;

namespace ProjectK.Common.Contracts.DuesModule;

public interface IDuesChargeRepository : IBaseEntityRepository<DuesCharge>
{
    /// <summary>Every charge in the kurin.</summary>
    Task<IReadOnlyList<DuesCharge>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>Every charge of these memberships, in whichever kurin.</summary>
    Task<IReadOnlyList<DuesCharge>> GetForMembershipsAsync(IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default);

    /// <summary>The kurin's charges from <paramref name="fromQuarter"/> on, tracked, for repricing them.</summary>
    Task<IReadOnlyList<DuesCharge>> GetTrackedFromQuarterAsync(Guid kurinKey, int fromQuarter, CancellationToken cancellationToken = default);

    /// <summary>Drops every charge of these memberships — the people behind them are gone. Through the tracker, so it commits with the caller.</summary>
    Task DeleteForMembershipsAsync(IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Drops a membership's charges from <paramref name="fromQuarter"/> on — the quarters after it
    /// closed. Through the tracker, so it commits with the caller.
    /// </summary>
    Task DeleteFromQuarterAsync(Guid membershipKey, int fromQuarter, CancellationToken cancellationToken = default);
}

public interface IDuesConcessionGrantRepository : IBaseEntityRepository<DuesConcessionGrant>
{
    /// <summary>Every пільга of the край given in the kurin, oldest first.</summary>
    Task<IReadOnlyList<DuesConcessionGrant>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The grant tracked, so a change to it is saved.</summary>
    Task<DuesConcessionGrant?> GetForUpdateAsync(Guid grantKey, CancellationToken cancellationToken = default);

    /// <summary>Drops every grant of these memberships — the people behind them are gone.</summary>
    Task DeleteForMembershipsAsync(IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default);
}

public interface IDuesConcessionRepository : IBaseEntityRepository<DuesConcession>
{
    /// <summary>Every пільга switch in the kurin, oldest first.</summary>
    Task<IReadOnlyList<DuesConcession>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>Drops every пільга switch of these memberships — the people behind them are gone.</summary>
    Task DeleteForMembershipsAsync(IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default);
}

public interface IDuesEntryRepository : IBaseEntityRepository<DuesEntry>
{
    /// <summary>Every entry in the kurin that has not been deleted, untracked.</summary>
    Task<IReadOnlyList<DuesEntry>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The live entries of these memberships, tracked with their trail, for marking them deleted together.</summary>
    Task<IReadOnlyList<DuesEntry>> GetForMembershipsAsync(IReadOnlyCollection<Guid> membershipKeys, CancellationToken cancellationToken = default);
}

public interface IGroupDuesRateRepository : IBaseEntityRepository<GroupDuesRate>
{
    /// <summary>Every гурток rate in the kurin, oldest first.</summary>
    Task<IReadOnlyList<GroupDuesRate>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IKurinDuesRateRepository : IBaseEntityRepository<KurinDuesRate>
{
    /// <summary>Every rate the kurin has set, oldest first.</summary>
    Task<IReadOnlyList<KurinDuesRate>> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}

public interface IKurinDuesSettingsRepository : IBaseEntityRepository<KurinDuesSettings>
{
    /// <summary>The kurin's settings, tracked — or null while it still pays the default way.</summary>
    Task<KurinDuesSettings?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);
}
