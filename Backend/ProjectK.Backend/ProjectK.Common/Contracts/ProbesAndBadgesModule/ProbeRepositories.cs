using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.ProbesAndBadgesModule;

namespace ProjectK.Common.Contracts.ProbesAndBadgesModule;

public interface IBadgeProgressRepository : IBaseEntityRepository<BadgeProgress>
{
    Task<BadgeProgress?> GetByMemberAndBadgeIdAsync(Guid memberKey, string badgeId, CancellationToken cancellationToken = default);
    Task<IEnumerable<BadgeProgress>> GetByMemberKeyAsync(Guid memberKey, CancellationToken cancellationToken = default);
    Task<IEnumerable<BadgeProgress>> GetByMemberKeysAsync(IEnumerable<Guid> memberKeys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes these people's badge progress. No foreign key ties it to the member row, so deleting a
    /// member — or a whole kurin of them — has to ask for this explicitly.
    /// </summary>
    Task DeleteForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);

    /// <summary>Every row earned in a kurin, untracked.</summary>
    Task<IReadOnlyList<BadgeProgress>> GetByKurinKeyAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>How many rows one person has here, without reading them.</summary>
    Task<int> CountByMemberKeyAsync(Guid memberKey, CancellationToken cancellationToken = default);
}

public interface IProbePointProgressRepository : IBaseEntityRepository<ProbePointProgress>
{
    Task<ProbePointProgress?> GetByMemberProbePointAsync(
        Guid memberKey,
        string probeId,
        string pointId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<ProbePointProgress>> GetByMemberAndProbeAsync(
        Guid memberKey,
        string probeId,
        CancellationToken cancellationToken = default);

    /// <summary>Every signed point in a kurin, untracked.</summary>
    Task<IReadOnlyList<ProbePointProgress>> GetSignedByKurinKeyAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes these people's signed probe points. No foreign key ties them to the member row, so
    /// deleting a member — or a whole kurin of them — has to ask for this explicitly.
    /// </summary>
    Task DeleteForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);
}

public interface IProbeProgressRepository : IBaseEntityRepository<ProbeProgress>
{
    Task<ProbeProgress?> GetByMemberAndProbeIdAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProbeProgress>> GetByMemberKeyAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>Every проба of these people: one query for a whole roster.</summary>
    Task<IEnumerable<ProbeProgress>> GetByMemberKeysAsync(IEnumerable<Guid> memberKeys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes these people's probe progress. No foreign key ties it to the member row, so deleting a
    /// member — or a whole kurin of them — has to ask for this explicitly.
    /// </summary>
    Task DeleteForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);

    /// <summary>Every row earned in a kurin, untracked.</summary>
    Task<IReadOnlyList<ProbeProgress>> GetByKurinKeyAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>How many rows one person has here, without reading them.</summary>
    Task<int> CountByMemberKeyAsync(Guid memberKey, CancellationToken cancellationToken = default);
}

public interface IProbeProjectRepository : IBaseEntityRepository<ProbeProject>
{
    /// <summary>One person's projects for one probe, oldest first, with their pictures; tracked.</summary>
    Task<IReadOnlyList<ProbeProject>> GetForMemberProbeAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default);

    /// <summary>One project with its pictures, tracked.</summary>
    Task<ProbeProject?> GetWithImagesAsync(Guid projectKey, CancellationToken cancellationToken = default);

    /// <summary>The person's third-probe file, tracked; null until the first write.</summary>
    Task<ThirdProbeFile?> GetFileAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default);

    void AddFile(ThirdProbeFile file);

    /// <summary>The third-probe files of these people, untracked: one read for a whole kurin.</summary>
    Task<IReadOnlyList<ThirdProbeFile>> GetFilesForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);

    /// <summary>The projects of these people, untracked, without pictures.</summary>
    Task<IReadOnlyList<ProbeProject>> GetProjectsForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Holds one person's third probe until the open transaction ends, so two requests that count
    /// projects, pictures or bytes before adding one run one after the other. The lock covers the
    /// file row and, while there is none, the place it would take.
    /// </summary>
    Task LockAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default);

    /// <summary>What one person's pictures and посвідка of a probe take in storage.</summary>
    Task<long> GetStoredBytesAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default);

    void AddImage(ProbeProjectImage image);

    void RemoveImages(IEnumerable<ProbeProjectImage> images);

    /// <summary>
    /// Every blob a project picture or a camp посвідка lives in: what the orphan cleanup must leave alone.
    /// </summary>
    Task<IReadOnlyList<string>> GetAllImageBlobNamesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes these people's projects, pictures and third-probe files. No foreign key ties them to the member row;
    /// the blobs go with the next orphan sweep.
    /// </summary>
    Task DeleteForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default);
}
