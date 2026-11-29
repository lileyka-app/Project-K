using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Infrastructure.Persistence;

namespace ProjectK.Infrastructure.Persistence.Repositories.ProbesAndBadgesModule;

public class BadgeProgressRepository : BaseEntityRepository<BadgeProgress>, IBadgeProgressRepository
{

    public BadgeProgressRepository(AppDbContext context) : base(context)
    {
    }

    public override async Task<BadgeProgress?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.BadgeProgresses
            .AsTracking()
            .FirstOrDefaultAsync(x => x.BadgeProgressKey == entityKey, cancellationToken);
    }

    public async Task<BadgeProgress?> GetByMemberAndBadgeIdAsync(Guid memberKey, string badgeId, CancellationToken cancellationToken = default)
    {
        return await Context.BadgeProgresses
            .AsTracking()
            .FirstOrDefaultAsync(
                x => x.MemberKey == memberKey && x.BadgeId == badgeId,
                cancellationToken);
    }

    public Task<int> CountByMemberKeyAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => Context.BadgeProgresses.CountAsync(x => x.MemberKey == memberKey, cancellationToken);

    public async Task<IReadOnlyList<BadgeProgress>> GetByKurinKeyAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        return await Context.BadgeProgresses
            .Where(x => x.KurinKey == kurinKey)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<BadgeProgress>> GetByMemberKeyAsync(Guid memberKey, CancellationToken cancellationToken = default)
    {
        return await Context.BadgeProgresses
            .Where(x => x.MemberKey == memberKey)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<BadgeProgress>> GetByMemberKeysAsync(IEnumerable<Guid> memberKeys, CancellationToken cancellationToken = default)
    {
        var keys = memberKeys as IReadOnlyCollection<Guid> ?? memberKeys.ToList();
        if (keys.Count == 0)
        {
            return Array.Empty<BadgeProgress>();
        }

        return await Context.BadgeProgresses
            .Where(x => keys.Contains(x.MemberKey))
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public override async Task<bool> ExistsAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.BadgeProgresses
            .AnyAsync(x => x.BadgeProgressKey == entityKey, cancellationToken);
    }

    public override void Update(BadgeProgress entity, CancellationToken cancellationToken = default) => MarkModified(entity);

    public async Task DeleteForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default)
    {
        if (memberKeys.Count == 0)
        {
            return;
        }

        // Through the tracker rather than ExecuteDelete: this runs inside a use case whose
        // SaveChanges has not happened yet, and an out-of-band delete would commit ahead of it.
        var rows = await Context.BadgeProgresses
            .Where(row => memberKeys.Contains(row.MemberKey))
            .ToListAsync(cancellationToken);

        Context.BadgeProgresses.RemoveRange(rows);
    }
}

public class ProbePointProgressRepository : BaseEntityRepository<ProbePointProgress>, IProbePointProgressRepository
{

    public ProbePointProgressRepository(AppDbContext context) : base(context)
    {
    }

    public override async Task<ProbePointProgress?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.ProbePointProgresses
            .AsTracking()
            .FirstOrDefaultAsync(x => x.ProbePointProgressKey == entityKey, cancellationToken);
    }

    public async Task<ProbePointProgress?> GetByMemberProbePointAsync(
        Guid memberKey,
        string probeId,
        string pointId,
        CancellationToken cancellationToken = default)
    {
        return await Context.ProbePointProgresses
            .AsTracking()
            .FirstOrDefaultAsync(
                x => x.MemberKey == memberKey && x.ProbeId == probeId && x.PointId == pointId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<ProbePointProgress>> GetSignedByKurinKeyAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        return await Context.ProbePointProgresses
            .Where(x => x.KurinKey == kurinKey && x.IsSigned)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ProbePointProgress>> GetByMemberAndProbeAsync(
        Guid memberKey,
        string probeId,
        CancellationToken cancellationToken = default)
    {
        return await Context.ProbePointProgresses
            .Where(x => x.MemberKey == memberKey && x.ProbeId == probeId)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public override async Task<bool> ExistsAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.ProbePointProgresses
            .AnyAsync(x => x.ProbePointProgressKey == entityKey, cancellationToken);
    }

    public override void Update(ProbePointProgress entity, CancellationToken cancellationToken = default) => MarkModified(entity);

    public async Task DeleteForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default)
    {
        if (memberKeys.Count == 0)
        {
            return;
        }

        // Through the tracker rather than ExecuteDelete: this runs inside a use case whose
        // SaveChanges has not happened yet, and an out-of-band delete would commit ahead of it.
        var rows = await Context.ProbePointProgresses
            .Where(row => memberKeys.Contains(row.MemberKey))
            .ToListAsync(cancellationToken);

        Context.ProbePointProgresses.RemoveRange(rows);
    }
}

public class ProbeProgressRepository : BaseEntityRepository<ProbeProgress>, IProbeProgressRepository
{

    public ProbeProgressRepository(AppDbContext context) : base(context)
    {
    }

    public override async Task<ProbeProgress?> GetByKeyAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.ProbeProgresses
            .AsTracking()
            .FirstOrDefaultAsync(x => x.ProbeProgressKey == entityKey, cancellationToken);
    }

    public async Task<ProbeProgress?> GetByMemberAndProbeIdAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default)
    {
        return await Context.ProbeProgresses
            .AsTracking()
            .FirstOrDefaultAsync(
                x => x.MemberKey == memberKey && x.ProbeId == probeId,
                cancellationToken);
    }

    public Task<int> CountByMemberKeyAsync(Guid memberKey, CancellationToken cancellationToken = default)
        => Context.ProbeProgresses.CountAsync(x => x.MemberKey == memberKey, cancellationToken);

    public async Task<IReadOnlyList<ProbeProgress>> GetByKurinKeyAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        return await Context.ProbeProgresses
            .Where(x => x.KurinKey == kurinKey)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ProbeProgress>> GetByMemberKeyAsync(Guid memberKey, CancellationToken cancellationToken = default)
    {
        return await Context.ProbeProgresses
            .Where(x => x.MemberKey == memberKey)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<ProbeProgress>> GetByMemberKeysAsync(IEnumerable<Guid> memberKeys, CancellationToken cancellationToken = default)
    {
        var keys = memberKeys as IReadOnlyCollection<Guid> ?? memberKeys.ToList();
        if (keys.Count == 0)
        {
            return Array.Empty<ProbeProgress>();
        }

        return await Context.ProbeProgresses
            .Where(x => keys.Contains(x.MemberKey))
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public override async Task<bool> ExistsAsync(Guid entityKey, CancellationToken cancellationToken = default)
    {
        return await Context.ProbeProgresses
            .AnyAsync(x => x.ProbeProgressKey == entityKey, cancellationToken);
    }

    public override void Update(ProbeProgress entity, CancellationToken cancellationToken = default) => MarkModified(entity);

    public async Task DeleteForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default)
    {
        if (memberKeys.Count == 0)
        {
            return;
        }

        // Through the tracker rather than ExecuteDelete: this runs inside a use case whose
        // SaveChanges has not happened yet, and an out-of-band delete would commit ahead of it.
        var rows = await Context.ProbeProgresses
            .Where(row => memberKeys.Contains(row.MemberKey))
            .ToListAsync(cancellationToken);

        Context.ProbeProgresses.RemoveRange(rows);
    }
}

public class ProbeProjectRepository : BaseEntityRepository<ProbeProject>, IProbeProjectRepository
{
    public ProbeProjectRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ProbeProject>> GetForMemberProbeAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default)
    {
        return await Context.ProbeProjects
            .AsTracking()
            .Include(project => project.Images)
            .Where(project => project.MemberKey == memberKey && project.ProbeId == probeId)
            .OrderBy(project => project.CreatedDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProbeProject?> GetWithImagesAsync(Guid projectKey, CancellationToken cancellationToken = default)
    {
        return await Context.ProbeProjects
            .AsTracking()
            .Include(project => project.Images)
            .FirstOrDefaultAsync(project => project.ProbeProjectKey == projectKey, cancellationToken);
    }

    public async Task<ThirdProbeFile?> GetFileAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default)
    {
        return await Context.ThirdProbeFiles
            .AsTracking()
            .FirstOrDefaultAsync(file => file.MemberKey == memberKey && file.ProbeId == probeId, cancellationToken);
    }

    public void AddFile(ThirdProbeFile file) => Context.ThirdProbeFiles.Add(file);

    public async Task LockAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default)
    {
        // UPDLOCK + HOLDLOCK takes a key-range lock on the unique (MemberKey, ProbeId) index, which
        // holds even before the row exists. Other providers (tests) have nothing to lock.
        if (Context.Database.IsSqlServer())
        {
            await Context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT COUNT(*) FROM ThirdProbeFiles WITH (UPDLOCK, HOLDLOCK) WHERE MemberKey = {memberKey} AND ProbeId = {probeId}",
                cancellationToken);
        }
    }

    public async Task<IReadOnlyList<ThirdProbeFile>> GetFilesForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default)
    {
        return await Context.ThirdProbeFiles
            .AsNoTracking()
            .Where(file => memberKeys.Contains(file.MemberKey))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProbeProject>> GetProjectsForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default)
    {
        return await Context.ProbeProjects
            .AsNoTracking()
            .Where(project => memberKeys.Contains(project.MemberKey))
            .ToListAsync(cancellationToken);
    }

    public async Task<long> GetStoredBytesAsync(Guid memberKey, string probeId, CancellationToken cancellationToken = default)
    {
        var pictures = await Context.ProbeProjectImages
            .Where(image => image.Project!.MemberKey == memberKey && image.Project.ProbeId == probeId)
            .SumAsync(image => (long?)image.Bytes, cancellationToken) ?? 0;
        var certificate = await Context.ThirdProbeFiles
            .Where(file => file.MemberKey == memberKey && file.ProbeId == probeId)
            .SumAsync(file => (long?)file.CampCertificateBytes, cancellationToken) ?? 0;
        return pictures + certificate;
    }

    public void AddImage(ProbeProjectImage image) => Context.ProbeProjectImages.Add(image);

    public void RemoveImages(IEnumerable<ProbeProjectImage> images) => Context.ProbeProjectImages.RemoveRange(images);

    public async Task<IReadOnlyList<string>> GetAllImageBlobNamesAsync(CancellationToken cancellationToken = default)
    {
        var pictures = await Context.ProbeProjectImages
            .AsNoTracking()
            .Select(image => image.BlobName)
            .ToListAsync(cancellationToken);
        var certificates = await Context.ThirdProbeFiles
            .AsNoTracking()
            .Where(file => file.CampCertificateBlobName != null)
            .Select(file => file.CampCertificateBlobName!)
            .ToListAsync(cancellationToken);

        return [.. pictures, .. certificates];
    }

    public async Task DeleteForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default)
    {
        if (memberKeys.Count == 0)
        {
            return;
        }

        // Through the tracker, like the other progress rows: an out-of-band delete would commit
        // ahead of the use case that asked for it. Pictures are loaded so they go in the same save.
        var rows = await Context.ProbeProjects
            .Include(project => project.Images)
            .Where(project => memberKeys.Contains(project.MemberKey))
            .ToListAsync(cancellationToken);

        Context.ProbeProjects.RemoveRange(rows);

        var files = await Context.ThirdProbeFiles
            .Where(file => memberKeys.Contains(file.MemberKey))
            .ToListAsync(cancellationToken);

        Context.ThirdProbeFiles.RemoveRange(files);
    }
}
