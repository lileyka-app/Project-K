using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.ScoreModule;

/// <summary>Held by key with no foreign key, as every score table: see <see cref="KurinScoreSettingsConfiguration"/>.</summary>
internal sealed class ScoreHistoryConfiguration : IEntityTypeConfiguration<ScoreHistory>
{
    public void Configure(EntityTypeBuilder<ScoreHistory> builder)
    {
        // The glossary renamed the score trail event to a history entry; the table and its key keep their stored names.
        builder.ToTable("ScoreTrailEvents");
        builder.HasKey(e => e.ScoreHistoryKey);
        builder.Property(e => e.ScoreHistoryKey).HasColumnName("ScoreTrailEventKey");
        builder.Property(e => e.Subject).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Action).HasMaxLength(50).IsRequired();
        builder.HasIndex(e => e.SubjectKey);
        builder.HasIndex(e => e.KurinKey);
    }
}
