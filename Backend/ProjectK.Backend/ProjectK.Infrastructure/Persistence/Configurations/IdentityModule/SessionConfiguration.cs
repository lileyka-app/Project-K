using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.IdentityModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.IdentityModule;

internal sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        // The glossary renamed the refresh token to a session; the table and its key keep their stored names.
        builder.ToTable("UserRefreshTokens");
        builder.HasKey(e => e.SessionKey);
        builder.Property(e => e.SessionKey).HasColumnName("UserRefreshTokenKey");
        builder.Property(e => e.Token)
            .HasMaxLength(512)
            .IsRequired();
        // Looked up by token on every refresh, and swept per user on a password change.
        builder.HasIndex(e => e.Token).IsUnique();
        builder.HasIndex(e => new { e.UserId, e.RevokedAtUtc });
        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
