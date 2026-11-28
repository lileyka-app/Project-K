using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.KurinModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.KurinModule;

internal sealed class MembershipConfiguration : IEntityTypeConfiguration<Membership>
{
    public void Configure(EntityTypeBuilder<Membership> builder)
    {
        builder.HasKey(e => e.MembershipKey);
        builder.Property(e => e.Kind).HasConversion<int>();
        builder.HasOne<Kurin>()
            .WithMany()
            .HasForeignKey(e => e.KurinKey)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Group>()
            .WithMany()
            .HasForeignKey(e => e.GroupKey)
            .OnDelete(DeleteBehavior.NoAction);

        // The reads this table exists for: everyone in a kurin, every kurin of one person,
        // and the scope of the account making a request.
        builder.HasIndex(e => new { e.KurinKey, e.LeftAtUtc });
        builder.HasIndex(e => new { e.MemberKey, e.LeftAtUtc });
        builder.HasIndex(e => new { e.UserKey, e.LeftAtUtc });

        // A person belongs to a kurin once at a time. Past memberships are excluded, so
        // rejoining after leaving is allowed and being in it twice at once is not.
        builder.HasIndex(e => new { e.MemberKey, e.KurinKey })
            .IsUnique()
            .HasFilter("[LeftAtUtc] IS NULL");
    }
}

internal sealed class MembershipGroupPeriodConfiguration : IEntityTypeConfiguration<MembershipGroupPeriod>
{
    public void Configure(EntityTypeBuilder<MembershipGroupPeriod> builder)
    {
        // The glossary renamed the stint to a period; the table and its key keep their stored names.
        builder.ToTable("MembershipGroupStints");
        builder.HasKey(e => e.MembershipGroupPeriodKey);
        builder.Property(e => e.MembershipGroupPeriodKey).HasColumnName("MembershipGroupStintKey");
        builder.HasOne(e => e.Membership)
            .WithMany()
            .HasForeignKey(e => e.MembershipKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => new { e.MembershipKey, e.ToUtc });
        builder.HasIndex(e => e.GroupKey);
    }
}

/// <summary>
/// Requests between kurins hold the person and both kurins by key: the record of who asked whom
/// outlives either side changing.
/// </summary>
internal sealed class MembershipTransferConfiguration : IEntityTypeConfiguration<MembershipTransfer>
{
    public void Configure(EntityTypeBuilder<MembershipTransfer> builder)
    {
        // The glossary renamed the membership request to a membership transfer; the table and its key keep their stored names.
        builder.ToTable("MembershipRequests");
        builder.HasKey(e => e.MembershipTransferKey);
        builder.Property(e => e.MembershipTransferKey).HasColumnName("MembershipRequestKey");
        builder.Property(e => e.Kind).HasConversion<int>();
        builder.Property(e => e.Status).HasConversion<int>();
        builder.Property(e => e.MembershipKind).HasConversion<int>();
        builder.Property(e => e.ConcurrencyStamp).IsConcurrencyToken();
        builder.HasIndex(e => e.FromKurinKey);
        builder.HasIndex(e => e.ToKurinKey);
        builder.HasIndex(e => e.MemberKey);
    }
}
