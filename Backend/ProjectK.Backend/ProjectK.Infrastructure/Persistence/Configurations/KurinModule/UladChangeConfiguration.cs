using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.KurinModule;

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
