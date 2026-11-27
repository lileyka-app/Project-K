using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Entities.JournalModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.JournalModule;

/// <summary>
/// The journal holds everything by key and names by snapshot, with no foreign key anywhere:
/// an entry has to outlive the person, the гурток and the record it describes.
/// </summary>
internal sealed class KurinJournalEntryConfiguration : IEntityTypeConfiguration<KurinJournalEntry>
{
    public void Configure(EntityTypeBuilder<KurinJournalEntry> builder)
    {
        // The glossary renamed the audit event to a journal entry; the table and its key keep their stored names.
        builder.ToTable("KurinAuditEvents");
        builder.HasKey(e => e.KurinJournalEntryKey);
        builder.Property(e => e.KurinJournalEntryKey).HasColumnName("KurinAuditEventKey");
        builder.Property(e => e.Area).HasConversion<int>();
        builder.Property(e => e.Action).HasMaxLength(KurinJournalEntry.ActionMaxLength).IsRequired();
        builder.Property(e => e.ActorName).HasMaxLength(KurinJournalEntry.NameMaxLength);
        builder.Property(e => e.ActorRole).HasMaxLength(KurinJournalEntry.RoleMaxLength).IsRequired();
        builder.Property(e => e.SubjectMemberName).HasMaxLength(KurinJournalEntry.NameMaxLength);
        builder.Property(e => e.SubjectLabel).HasMaxLength(KurinJournalEntry.LabelMaxLength).IsRequired();
        builder.Property(e => e.Note).HasMaxLength(KurinJournalEntry.NoteMaxLength);
        builder.Property(e => e.Changes)
            .HasConversion(
                changes => JsonSerializer.Serialize(changes, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<JournalChangeDto>>(json, (JsonSerializerOptions?)null) ?? new List<JournalChangeDto>(),
                new ValueComparer<List<JournalChangeDto>>(
                    (a, b) => JsonSerializer.Serialize(a, (JsonSerializerOptions?)null) == JsonSerializer.Serialize(b, (JsonSerializerOptions?)null),
                    changes => JsonSerializer.Serialize(changes, (JsonSerializerOptions?)null).GetHashCode(),
                    changes => JsonSerializer.Deserialize<List<JournalChangeDto>>(JsonSerializer.Serialize(changes, (JsonSerializerOptions?)null), (JsonSerializerOptions?)null)!))
            .IsRequired();
        builder.HasIndex(e => new { e.KurinKey, e.OccurredAtUtc }).IsDescending(false, true);
        builder.HasIndex(e => new { e.SubjectMemberKey, e.OccurredAtUtc });
        builder.HasIndex(e => e.SubjectKey);
        builder.HasIndex(e => e.ActorUserKey);
        builder.HasIndex(e => e.OccurredAtUtc);
    }
}
