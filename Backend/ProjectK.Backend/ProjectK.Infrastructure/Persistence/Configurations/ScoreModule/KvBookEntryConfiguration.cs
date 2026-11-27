using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.ScoreModule;

/// <summary>The КВ's private score, kept apart from the public ledger: see <see cref="KvBookCriterionConfiguration"/>.</summary>
internal sealed class KvBookEntryConfiguration : IEntityTypeConfiguration<KvBookEntry>
{
    public void Configure(EntityTypeBuilder<KvBookEntry> builder)
    {
        // The glossary renamed the private score entry to the Книга КВ; the table keeps its stored name.
        builder.ToTable("PrivateScoreEntries");
        builder.HasKey(e => e.PrivateScoreEntryKey);
        builder.Property(e => e.Note).HasMaxLength(500);
        builder.Ignore(e => e.IsDeleted);
        builder.HasIndex(e => e.KurinKey);
        builder.HasIndex(e => e.MembershipKey);
    }
}
