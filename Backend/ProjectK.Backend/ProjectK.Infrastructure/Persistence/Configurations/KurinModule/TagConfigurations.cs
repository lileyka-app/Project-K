using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Entities.KurinModule.Tags;
using ProjectK.Common.Entities.MemberModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.KurinModule;

internal sealed class KurinTagConfiguration : IEntityTypeConfiguration<KurinTag>
{
    public void Configure(EntityTypeBuilder<KurinTag> builder)
    {
        builder.HasKey(e => e.KurinTagKey);
        builder.Property(e => e.Name).HasMaxLength(KurinTagRules.MaxNameLength).IsRequired();
        builder.Property(e => e.ColorHex).HasMaxLength(16).IsRequired();
        builder.HasOne(e => e.Kurin)
            .WithMany()
            .HasForeignKey(e => e.KurinKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => new { e.KurinKey, e.Name }).IsUnique();
    }
}

internal sealed class KurinTagSettingsConfiguration : IEntityTypeConfiguration<KurinTagSettings>
{
    public void Configure(EntityTypeBuilder<KurinTagSettings> builder)
    {
        builder.HasKey(e => e.KurinKey);
        builder.HasOne<Kurin>()
            .WithOne()
            .HasForeignKey<KurinTagSettings>(e => e.KurinKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MemberTagConfiguration : IEntityTypeConfiguration<MemberTag>
{
    public void Configure(EntityTypeBuilder<MemberTag> builder)
    {
        builder.HasKey(e => new { e.KurinTagKey, e.MemberKey });
        builder.HasOne(e => e.Tag)
            .WithMany(t => t.Members)
            .HasForeignKey(e => e.KurinTagKey)
            .OnDelete(DeleteBehavior.Cascade);
        // A deleted card takes its tags with it.
        builder.HasOne<Member>()
            .WithMany()
            .HasForeignKey(e => e.MemberKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => e.MemberKey);
    }
}
