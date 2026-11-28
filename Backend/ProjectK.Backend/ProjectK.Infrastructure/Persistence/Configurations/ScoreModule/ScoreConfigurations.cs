using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.ScoreModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.ScoreModule;

/// <summary>
/// Score module. Kurins, гуртки, memberships and events are held by key with no foreign key, as
/// in dues. The two "only once" rules of точкування are unique indexes over the rows still
/// standing, so they hold whoever writes and however fast.
/// </summary>
internal sealed class KurinScoreSettingsConfiguration : IEntityTypeConfiguration<KurinScoreSettings>
{
    public void Configure(EntityTypeBuilder<KurinScoreSettings> builder)
    {
        builder.HasKey(e => e.KurinScoreSettingsKey);
        builder.Property(e => e.Algorithm).HasConversion<int>();
        builder.HasIndex(e => e.KurinKey).IsUnique();
    }
}

/// <summary>
/// The КВ's private score: its own two tables, so nothing of it can leak into a public read by
/// a missed filter — the public ledger simply never loads them.
/// </summary>
internal sealed class KvBookCriterionConfiguration : IEntityTypeConfiguration<KvBookCriterion>
{
    public void Configure(EntityTypeBuilder<KvBookCriterion> builder)
    {
        // The glossary renamed the private score criterion to the Книга КВ; the table keeps its stored name.
        builder.ToTable("PrivateScoreCriteria");
        builder.HasKey(e => e.PrivateScoreCriterionKey);
        builder.Property(e => e.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(e => e.KurinKey);
    }
}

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

/// <summary>One of the two «only once» rules of точкування: see <see cref="KurinScoreSettingsConfiguration"/>.</summary>
internal sealed class ScoreAttendanceConfiguration : IEntityTypeConfiguration<ScoreAttendance>
{
    public void Configure(EntityTypeBuilder<ScoreAttendance> builder)
    {
        builder.HasKey(e => e.ScoreAttendanceKey);
        builder.Ignore(e => e.IsRemoved);
        builder.HasIndex(e => new { e.MembershipKey, e.AgendaItemKey, e.OccurrenceStartUtc })
            .IsUnique()
            .HasFilter("[RemovedAtUtc] IS NULL")
            .HasDatabaseName("IX_ScoreAttendances_OnePerOccurrence");
        builder.HasIndex(e => new { e.KurinKey, e.AgendaItemKey });
    }
}

/// <summary>Held by key with no foreign key, as every score table: see <see cref="KurinScoreSettingsConfiguration"/>.</summary>
internal sealed class ScoreAttendanceRateConfiguration : IEntityTypeConfiguration<ScoreAttendanceRate>
{
    public void Configure(EntityTypeBuilder<ScoreAttendanceRate> builder)
    {
        builder.HasKey(e => e.ScoreAttendanceRateKey);
        builder.HasIndex(e => e.KurinKey);
        builder.HasIndex(e => e.AgendaCategoryKey).IsUnique().HasFilter("[AgendaCategoryKey] IS NOT NULL");
        builder.HasIndex(e => e.AgendaItemKey).IsUnique().HasFilter("[AgendaItemKey] IS NOT NULL");
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_ScoreAttendanceRates_OneTarget",
            "([AgendaCategoryKey] IS NULL AND [AgendaItemKey] IS NOT NULL) OR ([AgendaCategoryKey] IS NOT NULL AND [AgendaItemKey] IS NULL)"));
    }
}

/// <summary>One of the two «only once» rules of точкування: see <see cref="KurinScoreSettingsConfiguration"/>.</summary>
internal sealed class ScoreEntryConfiguration : IEntityTypeConfiguration<ScoreEntry>
{
    public void Configure(EntityTypeBuilder<ScoreEntry> builder)
    {
        builder.HasKey(e => e.ScoreEntryKey);
        builder.Property(e => e.Reason).HasMaxLength(500);
        builder.Ignore(e => e.IsDeleted);
        builder.HasIndex(e => new { e.MembershipKey, e.AgendaItemKey, e.OccurrenceStartUtc, e.ScoreItemKey })
            .IsUnique()
            .HasFilter("[MembershipKey] IS NOT NULL AND [AgendaItemKey] IS NOT NULL AND [ScoreItemKey] IS NOT NULL AND [DeletedAtUtc] IS NULL")
            .HasDatabaseName("IX_ScoreEntries_ItemOncePerPerson");
        builder.HasIndex(e => new { e.GroupKey, e.AgendaItemKey, e.OccurrenceStartUtc, e.ScoreItemKey })
            .IsUnique()
            .HasFilter("[GroupKey] IS NOT NULL AND [AgendaItemKey] IS NOT NULL AND [ScoreItemKey] IS NOT NULL AND [DeletedAtUtc] IS NULL")
            .HasDatabaseName("IX_ScoreEntries_ItemOncePerGroup");
        builder.HasIndex(e => e.KurinKey);
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_ScoreEntries_OneTarget",
            "([MembershipKey] IS NULL AND [GroupKey] IS NOT NULL) OR ([MembershipKey] IS NOT NULL AND [GroupKey] IS NULL)"));
    }
}

/// <summary>Held by key with no foreign key, as every score table: see <see cref="KurinScoreSettingsConfiguration"/>.</summary>
internal sealed class ScoreGroupMoveConfiguration : IEntityTypeConfiguration<ScoreGroupMove>
{
    public void Configure(EntityTypeBuilder<ScoreGroupMove> builder)
    {
        builder.HasKey(e => e.ScoreGroupMoveKey);
        builder.HasIndex(e => e.KurinKey);
        builder.HasIndex(e => e.MembershipKey);
    }
}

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

/// <summary>Held by key with no foreign key, as every score table: see <see cref="KurinScoreSettingsConfiguration"/>.</summary>
internal sealed class ScoreItemConfiguration : IEntityTypeConfiguration<ScoreItem>
{
    public void Configure(EntityTypeBuilder<ScoreItem> builder)
    {
        builder.HasKey(e => e.ScoreItemKey);
        builder.Property(e => e.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(e => e.KurinKey);
    }
}

/// <summary>Held by key with no foreign key, as every score table: see <see cref="KurinScoreSettingsConfiguration"/>.</summary>
internal sealed class ScoreNotHeldOccurrenceConfiguration : IEntityTypeConfiguration<ScoreNotHeldOccurrence>
{
    public void Configure(EntityTypeBuilder<ScoreNotHeldOccurrence> builder)
    {
        builder.HasKey(e => e.ScoreNotHeldOccurrenceKey);
        builder.HasIndex(e => new { e.AgendaItemKey, e.OccurrenceStartUtc })
            .IsUnique()
            .HasDatabaseName("IX_ScoreNotHeldOccurrences_OnePerOccurrence");
        builder.HasIndex(e => e.KurinKey);
    }
}

/// <summary>Held by key with no foreign key, as every score table: see <see cref="KurinScoreSettingsConfiguration"/>.</summary>
internal sealed class ScoreRuleConfiguration : IEntityTypeConfiguration<ScoreRule>
{
    public void Configure(EntityTypeBuilder<ScoreRule> builder)
    {
        builder.HasKey(e => e.ScoreRuleKey);
        builder.Property(e => e.Source).HasConversion<int>();
        builder.HasIndex(e => new { e.KurinKey, e.Source, e.Variant, e.FromDate }).IsUnique();
    }
}

/// <summary>Held by key with no foreign key, as every score table: see <see cref="KurinScoreSettingsConfiguration"/>.</summary>
internal sealed class ScoreStageConfiguration : IEntityTypeConfiguration<ScoreStage>
{
    public void Configure(EntityTypeBuilder<ScoreStage> builder)
    {
        builder.HasKey(e => e.ScoreStageKey);
        builder.Property(e => e.Name).HasMaxLength(100).IsRequired();
        builder.HasIndex(e => e.KurinKey);
    }
}
