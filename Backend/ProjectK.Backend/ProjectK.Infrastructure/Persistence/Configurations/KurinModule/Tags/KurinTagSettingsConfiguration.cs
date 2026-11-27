using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Entities.KurinModule.Tags;

namespace ProjectK.Infrastructure.Persistence.Configurations.KurinModule.Tags;

internal sealed class KurinTagSettingsConfiguration : IEntityTypeConfiguration<KurinTagSetup>
{
    public void Configure(EntityTypeBuilder<KurinTagSetup> builder)
    {
        builder.HasKey(e => e.KurinKey);
        builder.HasOne<Kurin>()
            .WithOne()
            .HasForeignKey<KurinTagSetup>(e => e.KurinKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
