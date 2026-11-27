using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.KurinModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.KurinModule;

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
