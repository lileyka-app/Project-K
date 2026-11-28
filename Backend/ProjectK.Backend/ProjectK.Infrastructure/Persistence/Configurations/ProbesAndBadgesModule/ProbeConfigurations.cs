using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.ProbesAndBadgesModule;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.ProbesAndBadgesModule;

internal sealed class BadgeProgressConfiguration : IEntityTypeConfiguration<BadgeProgress>
{
    public void Configure(EntityTypeBuilder<BadgeProgress> builder)
    {
        builder.HasKey(e => e.BadgeProgressKey);
        builder.Property(e => e.BadgeId)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(e => e.Status)
            .HasConversion<int>();
        builder.HasIndex(e => new { e.MemberKey, e.BadgeId })
            .IsUnique();
    }
}

internal sealed class ProbePointProgressConfiguration : IEntityTypeConfiguration<ProbePointProgress>
{
    public void Configure(EntityTypeBuilder<ProbePointProgress> builder)
    {
        builder.HasKey(e => e.ProbePointProgressKey);
        builder.Property(e => e.ProbeId)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(e => e.PointId)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(e => e.SignedByRole)
            .HasMaxLength(50);
        builder.HasIndex(e => new { e.MemberKey, e.ProbeId, e.PointId })
            .IsUnique();
    }
}

internal sealed class ProbeProgressConfiguration : IEntityTypeConfiguration<ProbeProgress>
{
    public void Configure(EntityTypeBuilder<ProbeProgress> builder)
    {
        builder.HasKey(e => e.ProbeProgressKey);
        builder.Property(e => e.ProbeId)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(e => e.Status)
            .HasConversion<int>();
        builder.HasIndex(e => new { e.MemberKey, e.ProbeId })
            .IsUnique();
    }
}

internal sealed class ProbeProjectConfiguration : IEntityTypeConfiguration<ProbeProject>
{
    public void Configure(EntityTypeBuilder<ProbeProject> builder)
    {
        const int shortText = ProbeProjectRules.MaxShortTextLength;
        builder.HasKey(e => e.ProbeProjectKey);
        builder.Property(e => e.ProbeId).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Title).HasMaxLength(shortText).IsRequired();
        builder.Property(e => e.Area).HasConversion<int?>();
        builder.Property(e => e.Reach).HasConversion<int>();
        builder.Property(e => e.SharedWith).HasMaxLength(shortText);
        builder.Property(e => e.Location).HasMaxLength(shortText);
        builder.Property(e => e.CommandantName).HasMaxLength(shortText);
        builder.Property(e => e.CommandantContact).HasMaxLength(shortText);
        builder.Property(e => e.Description).HasMaxLength(ProbeProjectRules.MaxTextLength).IsRequired();
        builder.Property(e => e.Goal).HasMaxLength(ProbeProjectRules.MaxTextLength).IsRequired();
        builder.Property(e => e.Plan).HasMaxLength(ProbeProjectRules.MaxTextLength).IsRequired();
        builder.Property(e => e.Results).HasMaxLength(ProbeProjectRules.MaxTextLength).IsRequired();
        builder.Property(e => e.CommandantComment).HasMaxLength(ProbeProjectRules.MaxCommentLength);
        builder.Property(e => e.ApprovedByName).HasMaxLength(200);
        builder.Property(e => e.CompletedByName).HasMaxLength(200);
        builder.Property(e => e.UpdatedByName).HasMaxLength(200);
        builder.HasIndex(e => new { e.MemberKey, e.ProbeId });
        builder.HasMany(e => e.Images)
            .WithOne(i => i.Project)
            .HasForeignKey(i => i.ProbeProjectKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ProbeProjectImageConfiguration : IEntityTypeConfiguration<ProbeProjectImage>
{
    public void Configure(EntityTypeBuilder<ProbeProjectImage> builder)
    {
        builder.HasKey(e => e.ProbeProjectImageKey);
        builder.Property(e => e.BlobName)
            .HasMaxLength(300)
            .IsRequired();
    }
}

internal sealed class ThirdProbeFileConfiguration : IEntityTypeConfiguration<ThirdProbeFile>
{
    public void Configure(EntityTypeBuilder<ThirdProbeFile> builder)
    {
        const int shortText = ProbeProjectRules.MaxShortTextLength;
        builder.HasKey(e => e.ThirdProbeFileKey);
        builder.Property(e => e.ProbeId).HasMaxLength(200).IsRequired();
        builder.Property(e => e.MentorZvyazkovyi).HasMaxLength(shortText);
        builder.Property(e => e.MentorVporiadnyk).HasMaxLength(shortText);
        builder.Property(e => e.MentorReferent).HasMaxLength(shortText);
        builder.Property(e => e.ReflectionWith).HasMaxLength(shortText);
        builder.Property(e => e.ReflectionConfirmedByName).HasMaxLength(200);
        builder.Property(e => e.StagesUpdatedByName).HasMaxLength(200);
        builder.Property(e => e.CampKind).HasConversion<int?>();
        builder.Property(e => e.CampName).HasMaxLength(shortText);
        builder.Property(e => e.CampCertificateBlobName).HasMaxLength(300);
        builder.Property(e => e.CampCertificateContentType).HasMaxLength(100);
        builder.Property(e => e.CampCertificateFileName).HasMaxLength(shortText);
        builder.Property(e => e.PhysicalBadgeId).HasMaxLength(200);
        builder.Property(e => e.Resume).HasMaxLength(ProbeProjectRules.MaxResumeLength).IsRequired();
        builder.Property(e => e.UpdatedByName).HasMaxLength(200);
        builder.HasIndex(e => new { e.MemberKey, e.ProbeId }).IsUnique();
    }
}
