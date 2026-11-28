using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.KurinModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.AgendaModule;

internal sealed class AgendaAssignmentConfiguration : IEntityTypeConfiguration<AgendaAssignment>
{
    public void Configure(EntityTypeBuilder<AgendaAssignment> builder)
    {
        builder.HasKey(e => e.AgendaAssignmentKey);
        builder.Property(e => e.TargetType).HasConversion<int>();
        builder.HasOne(e => e.AgendaItem)
            .WithMany(a => a.Assignments)
            .HasForeignKey(e => e.AgendaItemKey)
            .OnDelete(DeleteBehavior.Cascade);
        // One target appears once per item; also the lookup path for "what is assigned to me".
        builder.Property(e => e.CompletionMode).HasConversion<int>();
        builder.Property(e => e.Status).HasConversion<int>();
        builder.HasIndex(e => new { e.AgendaItemKey, e.TargetType, e.TargetKey }).IsUnique();
        builder.HasIndex(e => new { e.TargetType, e.TargetKey });
    }
}

internal sealed class AgendaAssignmentProgressConfiguration : IEntityTypeConfiguration<AgendaAssignmentProgress>
{
    public void Configure(EntityTypeBuilder<AgendaAssignmentProgress> builder)
    {
        builder.HasKey(e => e.AgendaAssignmentProgressKey);
        builder.Property(e => e.Status).HasConversion<int>();
        builder.HasOne(e => e.Assignment)
            .WithMany(a => a.Progress)
            .HasForeignKey(e => e.AgendaAssignmentKey)
            .OnDelete(DeleteBehavior.Cascade);
        // One part per person per target; a second move overwrites the row.
        builder.HasIndex(e => new { e.AgendaAssignmentKey, e.MemberKey }).IsUnique();
    }
}

internal sealed class AgendaCategoryConfiguration : IEntityTypeConfiguration<AgendaCategory>
{
    public void Configure(EntityTypeBuilder<AgendaCategory> builder)
    {
        builder.HasKey(e => e.AgendaCategoryKey);
        builder.Property(e => e.Name).HasMaxLength(100).IsRequired();
        builder.Property(e => e.ColorHex).HasMaxLength(32).IsRequired();
        builder.Property(e => e.Icon).HasMaxLength(64);
        builder.Property(e => e.DefaultDescription).HasMaxLength(2000);
        // Cascade: an event group belongs to its kurin and dies with it (so the seeder's kurin reset
        // and any kurin delete clear categories automatically). The item→category side is NoAction to
        // keep this the only cascade path to AgendaItems.
        builder.HasOne<Kurin>()
            .WithMany()
            .HasForeignKey(e => e.KurinKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => new { e.KurinKey, e.IsArchived });
    }
}

internal sealed class AgendaItemConfiguration : IEntityTypeConfiguration<AgendaItem>
{
    public void Configure(EntityTypeBuilder<AgendaItem> builder)
    {
        builder.HasKey(e => e.AgendaItemKey);
        builder.Property(e => e.Kind).HasConversion<int>();
        builder.Property(e => e.Status).HasConversion<int>();
        builder.Property(e => e.RecurrenceFrequency).HasConversion<int>();
        builder.Property(e => e.Title).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(2000);
        builder.Property(e => e.Location).HasMaxLength(200);
        builder.HasOne<Kurin>()
            .WithMany()
            .HasForeignKey(e => e.KurinKey)
            .OnDelete(DeleteBehavior.Cascade);
        // The calendar queries by kurin and date window, so index both.
        builder.HasIndex(e => new { e.KurinKey, e.StartUtc });
        // Every feed filters active vs archived, and the nightly sweep looks for old archived rows.
        builder.HasIndex(e => new { e.KurinKey, e.ArchivedAtUtc });
        // NoAction (not SetNull) so Kurin keeps a single cascade path to AgendaItems: Category→Kurin
        // is Cascade, and a second Kurin→Category→item(SetNull) path would trip SQL Server 1785.
        // DeleteAgendaCategoryCommand nulls out referencing items itself before removing the group.
        builder.HasOne(e => e.Category)
            .WithMany()
            .HasForeignKey(e => e.AgendaCategoryKey)
            .OnDelete(DeleteBehavior.NoAction);
    }
}

internal sealed class AgendaResponseConfiguration : IEntityTypeConfiguration<AgendaResponse>
{
    public void Configure(EntityTypeBuilder<AgendaResponse> builder)
    {
        builder.HasKey(e => e.AgendaResponseKey);
        builder.Property(e => e.Status).HasConversion<int>();
        builder.HasOne(e => e.AgendaItem)
            .WithMany(a => a.Responses)
            .HasForeignKey(e => e.AgendaItemKey)
            .OnDelete(DeleteBehavior.Cascade);
        // One answer per user per occurrence, NULL being the one-off event itself. SQL Server treats
        // NULLs as equal in a unique index, which is exactly the one-row-per-user rule a one-off
        // needs — but EF would add a «IS NOT NULL» filter by default and exempt those rows, so the
        // filter is switched off. The RSVP list also queries by item and occurrence.
        builder.HasIndex(e => new { e.AgendaItemKey, e.UserKey, e.OccurrenceStartUtc }).IsUnique().HasFilter(null);
    }
}

internal sealed class CalendarFeedConfiguration : IEntityTypeConfiguration<CalendarFeed>
{
    public void Configure(EntityTypeBuilder<CalendarFeed> builder)
    {
        builder.HasKey(e => e.CalendarFeedKey);
        builder.Property(e => e.TokenHash)
            .HasMaxLength(64)
            .IsFixedLength()
            .IsUnicode(false)
            .IsRequired();
        builder.Property(e => e.RevokedReason).HasConversion<int>();
        // Looked up by hash on every fetch, and swept per user by a security change.
        builder.HasIndex(e => e.TokenHash).IsUnique();
        builder.HasIndex(e => new { e.UserId, e.RevokedAtUtc });
        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
