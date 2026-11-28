using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Entities.MemberModule;
using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.KurinModule;

internal sealed class GroupConfiguration : IEntityTypeConfiguration<Group>
{
    public void Configure(EntityTypeBuilder<Group> builder)
    {
        builder.HasKey(e => e.GroupKey);
        builder.Property(e => e.Description)
            .HasMaxLength(1000);
        builder.Property(e => e.SilhouetteBlobName)
            .HasMaxLength(500);
        builder.Property(e => e.ProbeEdition)
            .HasMaxLength(64);
        builder.HasOne(e => e.Kurin)
            .WithMany(k => k.Groups)
            .HasForeignKey(e => e.KurinKey)
            .OnDelete(DeleteBehavior.Cascade);

        // A dissolved гурток is gone everywhere but the archive, which reads past this filter.
        builder.HasQueryFilter(e => e.DissolvedAtUtc == null);
    }
}

internal sealed class KurinCardSharingConfiguration : IEntityTypeConfiguration<KurinCardSharing>
{
    public void Configure(EntityTypeBuilder<KurinCardSharing> builder)
    {
        builder.HasKey(e => e.KurinCardSharingKey);
        builder.Property(e => e.MinorFields).HasConversion<int>();
        builder.HasIndex(e => e.KurinKey).IsUnique();
    }
}

internal sealed class KurinConfiguration : IEntityTypeConfiguration<Kurin>
{
    public void Configure(EntityTypeBuilder<Kurin> builder)
    {
        builder.Property(e => e.Branch).HasConversion<int>();
        builder.HasKey(e => e.KurinKey);
        builder.Property(e => e.KraiCode)
            .HasMaxLength(8)
            .HasDefaultValue(Krai.Ukraine);
        builder.HasOne<Krai>()
            .WithMany()
            .HasForeignKey(e => e.KraiCode)
            .OnDelete(DeleteBehavior.Restrict);
        // A number is the kurin's within its край and гілка: two краї can each have a kurin 12,
        // and a УПЮ kurin 5 stands beside a УСП kurin 5. This guards the main гілка; a second
        // гілка's number is checked by the handlers that set it (IKurinRepository.IsNumberTakenAsync).
        builder.HasIndex(e => new { e.KraiCode, e.Branch, e.Number }).IsUnique();
        builder.HasMany(e => e.Branches)
            .WithOne()
            .HasForeignKey(b => b.KurinKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(e => e.Branches).AutoInclude();
        builder.Ignore(e => e.Numbering);
        builder.Ignore(e => e.IsScoreEnabled);
        builder.Property(e => e.RoleNames).HasMaxLength(2000);
        builder.Property(e => e.EmblemBlobName).HasMaxLength(512);
        builder.Property(e => e.Stanytsia)
            .HasMaxLength(120);
        builder.Property(e => e.RegionOrCountry)
            .HasMaxLength(120);
        builder.Property(e => e.NamedAfter)
            .HasMaxLength(200);
        builder.Property(e => e.Description)
            .HasMaxLength(4000);
    }
}

internal sealed class LeadershipConfiguration : IEntityTypeConfiguration<Leadership>
{
    public void Configure(EntityTypeBuilder<Leadership> builder)
    {
        builder.HasKey(e => e.LeadershipKey);
        builder.Property(e => e.Type)
            .HasConversion<int>();
        builder.HasIndex(e => new { e.Type, e.KurinKey, e.GroupKey });
        builder.HasOne<Kurin>()
            .WithMany()
            .HasForeignKey(e => e.KurinKey)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Group>()
            .WithOne()
            .HasForeignKey<Leadership>(e => e.GroupKey)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MentorAssignmentConfiguration : IEntityTypeConfiguration<MentorAssignment>
{
    public void Configure(EntityTypeBuilder<MentorAssignment> builder)
    {
        builder.HasKey(e => e.MentorAssignmentKey);
        builder.HasOne<Group>()
            .WithMany()
            .HasForeignKey(e => e.GroupKey)
            .OnDelete(DeleteBehavior.Cascade);
        // The query filter that follows the гурток's (a впорядник of a dissolved гурток leads nothing) needs
        // the context, so AppDbContext sets it.
        // Revoking keeps the row as history, so the pair may repeat: one active assignment at a
        // time, any number of revoked ones. Unfiltered, re-assigning a mentor to a group they
        // had been removed from failed on this index with a 500.
        builder.HasIndex(e => new { e.MentorUserKey, e.GroupKey })
            .IsUnique()
            .HasFilter("[RevokedAtUtc] IS NULL");
        builder.HasIndex(e => e.MentorUserKey)
            .HasFilter("[RevokedAtUtc] IS NULL");
    }
}

internal sealed class OfficeConfiguration : IEntityTypeConfiguration<Office>
{
    public void Configure(EntityTypeBuilder<Office> builder)
    {
        // The glossary renamed the leadership history row to an office; the table keeps its stored name.
        builder.ToTable("LeadershipHistories");
        builder.HasKey(e => e.LeadershipHistoryKey);
        builder.HasOne<Member>()
            .WithMany()
            .HasForeignKey(e => e.MemberKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Leadership)
            .WithMany(l => l.LeadershipHistories)
            .HasForeignKey(e => e.LeadershipKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => new { e.LeadershipKey, e.Role, e.StartDate });
        builder.HasIndex(e => new { e.MemberKey, e.StartDate });
    }
}

internal sealed class UladChangeConfiguration : IEntityTypeConfiguration<UladChange>
{
    public void Configure(EntityTypeBuilder<UladChange> builder)
    {
        // The glossary renamed the kurin branch request to an ulad change; the table and its key keep their stored names.
        builder.ToTable("KurinBranchRequests");
        builder.HasKey(e => e.UladChangeKey);
        builder.Property(e => e.UladChangeKey).HasColumnName("KurinBranchRequestKey");
        builder.Property(e => e.Status).HasConversion<int>();
        builder.Property(e => e.Note).HasMaxLength(UladChange.NoteMaxLength);
        builder.Ignore(e => e.WantedUlads);
        builder.HasIndex(e => new { e.KurinKey, e.Status });
        // A kurin keeps one request open: the submit replaces it, and this stops two at once.
        builder.HasIndex(e => e.KurinKey)
            .IsUnique()
            .HasFilter($"[Status] = {(int)UladChangeStatus.Pending}")
            .HasDatabaseName("IX_KurinBranchRequests_KurinKey_Pending");
        builder.HasOne<Kurin>()
            .WithMany()
            .HasForeignKey(e => e.KurinKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class UladNumberConfiguration : IEntityTypeConfiguration<UladNumber>
{
    public void Configure(EntityTypeBuilder<UladNumber> builder)
    {
        builder.ToTable("KurinBranches");
        builder.HasKey(e => new { e.KurinKey, e.Branch });
        builder.Property(e => e.Branch).HasConversion<int>();
        builder.Property(e => e.KraiCode).HasMaxLength(8);
        // Every number of every гілка is the kurin's alone in its край, the second гілка too:
        // two approvals at once cannot both take УПС 12.
        builder.HasIndex(e => new { e.KraiCode, e.Branch, e.Number }).IsUnique();
    }
}
