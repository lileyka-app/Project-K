using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.DuesModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.DuesModule;

/// <summary>Held by key with no foreign key, as every dues table: see <see cref="KurinDuesRateConfiguration"/>.</summary>
internal sealed class DuesChargeConfiguration : IEntityTypeConfiguration<DuesCharge>
{
    public void Configure(EntityTypeBuilder<DuesCharge> builder)
    {
        builder.HasKey(e => e.DuesChargeKey);
        builder.HasIndex(e => new { e.MembershipKey, e.Quarter }).IsUnique();
        builder.HasIndex(e => e.KurinKey);
    }
}

/// <summary>Held by key with no foreign key, as every dues table: see <see cref="KurinDuesRateConfiguration"/>.</summary>
internal sealed class DuesConcessionConfiguration : IEntityTypeConfiguration<DuesConcession>
{
    public void Configure(EntityTypeBuilder<DuesConcession> builder)
    {
        builder.HasKey(e => e.DuesConcessionKey);
        builder.HasIndex(e => new { e.MembershipKey, e.FromQuarter }).IsUnique();
        builder.HasIndex(e => e.KurinKey);
    }
}

/// <summary>Held by key with no foreign key, as every dues table: see <see cref="KurinDuesRateConfiguration"/>.</summary>
internal sealed class DuesConcessionGrantConfiguration : IEntityTypeConfiguration<DuesConcessionGrant>
{
    public void Configure(EntityTypeBuilder<DuesConcessionGrant> builder)
    {
        builder.HasKey(e => e.DuesConcessionGrantKey);
        builder.HasIndex(e => e.KurinKey);
        builder.HasIndex(e => e.MembershipKey);
        builder.Property(e => e.ConcessionKey).HasMaxLength(40);
        builder.Property(e => e.Name).HasMaxLength(80);
        builder.Property(e => e.Kind).HasMaxLength(16);
        builder.Property(e => e.Value).HasPrecision(18, 2);
        builder.Property(e => e.Parts).HasConversion<int>();
        builder.Property(e => e.Reason).HasMaxLength(500);
    }
}

/// <summary>Held by key with no foreign key, as every dues table: see <see cref="KurinDuesRateConfiguration"/>.</summary>
internal sealed class DuesEntryConfiguration : IEntityTypeConfiguration<DuesEntry>
{
    public void Configure(EntityTypeBuilder<DuesEntry> builder)
    {
        builder.HasKey(e => e.DuesEntryKey);
        builder.Property(e => e.Amount).HasPrecision(18, 2);
        builder.Property(e => e.Kind).HasConversion<int>();
        builder.Property(e => e.Method).HasConversion<int>();
        builder.Property(e => e.CounterMethod).HasConversion<int?>();
        builder.Property(e => e.Note).HasMaxLength(500);
        builder.Ignore(e => e.IsVerified);
        builder.Ignore(e => e.IsDeleted);
        builder.HasIndex(e => new { e.KurinKey, e.GroupKey });
        builder.HasIndex(e => e.MembershipKey);
    }
}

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

/// <summary>Held by key with no foreign key, as every dues table: see <see cref="KurinDuesRateConfiguration"/>.</summary>
internal sealed class GroupDuesRateConfiguration : IEntityTypeConfiguration<GroupDuesRate>
{
    public void Configure(EntityTypeBuilder<GroupDuesRate> builder)
    {
        builder.HasKey(e => e.GroupDuesRateKey);
        builder.Property(e => e.GroupShare).HasPrecision(18, 2);
        builder.HasIndex(e => new { e.GroupKey, e.FromQuarter }).IsUnique();
        builder.HasIndex(e => e.KurinKey);
    }
}

/// <summary>
/// Dues module. Money is decimal(18,2) everywhere; quarters are DuesQuarter.Index. Kurins, гуртки
/// and memberships are held by key with no foreign key: money outlives a deleted гурток.
/// </summary>
internal sealed class KurinDuesRateConfiguration : IEntityTypeConfiguration<KurinDuesRate>
{
    public void Configure(EntityTypeBuilder<KurinDuesRate> builder)
    {
        builder.HasKey(e => e.KurinDuesRateKey);
        builder.Property(e => e.StanytsiaFull).HasPrecision(18, 2);
        builder.Property(e => e.StanytsiaReduced).HasPrecision(18, 2);
        builder.Property(e => e.KurinShare).HasPrecision(18, 2);
        builder.Property(e => e.KurinReduced).HasPrecision(18, 2);
        builder.Property(e => e.KraiFull).HasPrecision(18, 2);
        builder.Property(e => e.KraiReduced).HasPrecision(18, 2);
        // A plain JSON column rather than an owned collection: rates are read untracked and saved
        // back with Update, which owned collections cannot do.
        builder.Property(e => e.Articles)
            .HasConversion(
                a => JsonSerializer.Serialize(a, (JsonSerializerOptions?)null),
                json => JsonSerializer.Deserialize<List<KurinDuesArticle>>(json, (JsonSerializerOptions?)null) ?? new List<KurinDuesArticle>(),
                new ValueComparer<List<KurinDuesArticle>>(
                    (a, b) => JsonSerializer.Serialize(a, (JsonSerializerOptions?)null) == JsonSerializer.Serialize(b, (JsonSerializerOptions?)null),
                    a => JsonSerializer.Serialize(a, (JsonSerializerOptions?)null).GetHashCode(),
                    a => JsonSerializer.Deserialize<List<KurinDuesArticle>>(JsonSerializer.Serialize(a, (JsonSerializerOptions?)null), (JsonSerializerOptions?)null)!));
        // One rate per tag per quarter, and one for everyone: the null tag is a value here, so the
        // index must not get EF's default IS NOT NULL filter.
        builder.HasIndex(e => new { e.KurinKey, e.TagKey, e.FromQuarter }).IsUnique().HasFilter(null);
    }
}

/// <summary>Held by key with no foreign key, as every dues table: see <see cref="KurinDuesRateConfiguration"/>.</summary>
internal sealed class KurinDuesSettingsConfiguration : IEntityTypeConfiguration<KurinDuesSettings>
{
    public void Configure(EntityTypeBuilder<KurinDuesSettings> builder)
    {
        builder.HasKey(e => e.KurinDuesSettingsKey);
        builder.Property(e => e.ChargeTiming).HasConversion<int>();
        builder.HasIndex(e => e.KurinKey).IsUnique();
    }
}
