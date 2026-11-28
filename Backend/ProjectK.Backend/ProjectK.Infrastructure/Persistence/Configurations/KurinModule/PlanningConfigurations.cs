using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.KurinModule.Planning;

namespace ProjectK.Infrastructure.Persistence.Configurations.KurinModule;

internal sealed class ParticipantBusyRangeConfiguration : IEntityTypeConfiguration<ParticipantBusyRange>
{
    public void Configure(EntityTypeBuilder<ParticipantBusyRange> builder)
    {
        builder.HasKey(e => e.ParticipantBusyRangeKey);
        builder.HasOne(e => e.PlanningParticipant)
            .WithMany(pp => pp.BusyRanges)
            .HasForeignKey(e => e.PlanningParticipantKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PlanningParticipantConfiguration : IEntityTypeConfiguration<PlanningParticipant>
{
    public void Configure(EntityTypeBuilder<PlanningParticipant> builder)
    {
        builder.HasKey(e => e.PlanningParticipantKey);
        builder.HasOne(e => e.PlanningSession)
            .WithMany(ps => ps.Participants)
            .HasForeignKey(e => e.PlanningSessionKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PlanningSessionConfiguration : IEntityTypeConfiguration<PlanningSession>
{
    public void Configure(EntityTypeBuilder<PlanningSession> builder)
    {
        builder.HasKey(e => e.PlanningSessionKey);
        builder.HasOne(e => e.Kurin)
            .WithMany(k => k.PlanningSessions)
            .HasForeignKey(e => e.KurinKey)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
