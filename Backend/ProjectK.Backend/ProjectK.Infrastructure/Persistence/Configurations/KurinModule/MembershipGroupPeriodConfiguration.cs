using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.KurinModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.KurinModule;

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
