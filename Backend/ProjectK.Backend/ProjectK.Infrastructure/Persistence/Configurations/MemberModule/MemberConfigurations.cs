using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.MemberModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.MemberModule;

internal sealed class MemberAwardConfiguration : IEntityTypeConfiguration<MemberAward>
{
    public void Configure(EntityTypeBuilder<MemberAward> builder)
    {
        builder.HasKey(e => e.MemberAwardKey);
        builder.Property(e => e.Level)
            .HasConversion<int?>();
        builder.Property(e => e.CatalogId).HasMaxLength(MemberAward.CatalogIdMaxLength);
        builder.Property(e => e.Status)
            .HasConversion<int>();
        builder.HasIndex(e => new { e.MemberKey, e.Level });
        builder.HasOne(e => e.Member)
            .WithMany(m => m.MemberAwards)
            .HasForeignKey(e => e.MemberKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MemberCardShareConfiguration : IEntityTypeConfiguration<MemberCardShare>
{
    public void Configure(EntityTypeBuilder<MemberCardShare> builder)
    {
        builder.HasKey(e => e.MemberCardShareKey);
        builder.Property(e => e.Fields).HasConversion<int>();
        builder.Property(e => e.LinkToken).HasMaxLength(64);
        builder.HasIndex(e => e.MemberKey).IsUnique();
        builder.HasIndex(e => e.LinkToken).IsUnique().HasFilter("[LinkToken] IS NOT NULL");
    }
}

internal sealed class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.HasKey(e => e.MemberKey);
        builder.Property(e => e.PublicId)
            .HasMaxLength(20)
            .IsRequired();
        builder.HasIndex(e => e.PublicId)
            .IsUnique();
        builder.HasOne<AppUser>()
            .WithOne()
            .HasForeignKey<Member>(e => e.UserKey)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class MemberLifeEntryConfiguration : IEntityTypeConfiguration<MemberLifeEntry>
{
    public void Configure(EntityTypeBuilder<MemberLifeEntry> builder)
    {
        builder.HasKey(e => e.MemberLifeEntryKey);
        builder.Property(e => e.Kind).HasConversion<int>();
        builder.Property(e => e.Course).HasConversion<int?>();
        builder.Property(e => e.Title).HasMaxLength(MemberLifeEntry.TitleMaxLength);
        builder.Property(e => e.Place).HasMaxLength(MemberLifeEntry.PlaceMaxLength);
        builder.Property(e => e.Commandant).HasMaxLength(MemberLifeEntry.PersonMaxLength);
        builder.Property(e => e.Role).HasMaxLength(MemberLifeEntry.RoleMaxLength);
        builder.HasIndex(e => e.MemberKey);
        builder.HasOne(e => e.Member)
            .WithMany()
            .HasForeignKey(e => e.MemberKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MemberWarningConfiguration : IEntityTypeConfiguration<MemberWarning>
{
    public void Configure(EntityTypeBuilder<MemberWarning> builder)
    {
        builder.HasIndex(e => new { e.KurinKey, e.RevokedAtUtc });
        builder.HasKey(e => e.MemberWarningKey);
        builder.Property(e => e.Level)
            .HasConversion<int>();
        builder.HasIndex(e => new { e.MemberKey, e.Level });
        builder.HasIndex(e => e.ExpiresAtUtc);
        builder.HasOne(e => e.Member)
            .WithMany(m => m.MemberWarnings)
            .HasForeignKey(e => e.MemberKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PlastLevelHistoryConfiguration : IEntityTypeConfiguration<PlastLevelHistory>
{
    public void Configure(EntityTypeBuilder<PlastLevelHistory> builder)
    {
        builder.HasKey(e => e.PlastLevelHistoryKey);
        builder.HasOne(e => e.Member)
            .WithMany(m => m.PlastLevelHistory)
            .HasForeignKey(e => e.MemberKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Property(e => e.PlastLevel)
            .HasConversion<int>();
    }
}
