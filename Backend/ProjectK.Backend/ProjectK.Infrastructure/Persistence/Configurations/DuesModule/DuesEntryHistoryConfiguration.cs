using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.DuesModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.DuesModule;

internal sealed class DuesEntryHistoryConfiguration : IEntityTypeConfiguration<DuesEntryHistory>
{
    public void Configure(EntityTypeBuilder<DuesEntryHistory> builder)
    {
        // The glossary renamed the dues entry event to a history entry; the table and its key keep their stored names.
        builder.ToTable("DuesEntryEvents");
        builder.HasKey(e => e.DuesEntryHistoryKey);
        builder.Property(e => e.DuesEntryHistoryKey).HasColumnName("DuesEntryEventKey");
        builder.Property(e => e.Action).HasMaxLength(50).IsRequired();
        builder.HasOne(e => e.DuesEntry)
            .WithMany(e => e.History)
            .HasForeignKey(e => e.DuesEntryKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
