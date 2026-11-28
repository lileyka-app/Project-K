using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Entities.KurinModule;

namespace ProjectK.Infrastructure.Persistence.Configurations.IdentityModule;

internal sealed class AccountInvitationConfiguration : IEntityTypeConfiguration<AccountInvitation>
{
    public void Configure(EntityTypeBuilder<AccountInvitation> builder)
    {
        // The glossary renamed the invitation to an account invitation; the table and its key keep their stored names.
        builder.ToTable("Invitations");
        builder.HasKey(e => e.AccountInvitationKey);
        builder.Property(e => e.AccountInvitationKey).HasColumnName("InvitationKey");
        builder.HasOne(e => e.WaitlistEntry)
            .WithMany()
            .HasForeignKey(e => e.WaitlistEntryKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.TargetUser)
            .WithMany()
            .HasForeignKey(e => e.TargetUserKey)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(e => e.Token).IsUnique();
    }
}

/// <summary>
/// The kurin an account stepped into. With the database forgetting it alongside the kurin,
/// no new path of deletion can leave an account scoped to a kurin that is gone (STAB-05).
/// </summary>
internal sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.HasOne<Kurin>()
            .WithMany()
            .HasForeignKey(user => user.ActiveKurinKey)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class DismissedDutyConfiguration : IEntityTypeConfiguration<DismissedDuty>
{
    public void Configure(EntityTypeBuilder<DismissedDuty> builder)
    {
        builder.HasKey(e => e.DismissedDutyKey);
        builder.Property(e => e.DutyKey)
            .HasMaxLength(DismissedDuty.DutyKeyMaxLength)
            .IsRequired();
        builder.Property(e => e.Fingerprint)
            .HasMaxLength(DismissedDuty.FingerprintMaxLength)
            .IsRequired();
        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => new { e.UserKey, e.DutyKey }).IsUnique();
        builder.HasIndex(e => e.DismissedAtUtc);
    }
}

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

internal sealed class UserTileLayoutConfiguration : IEntityTypeConfiguration<UserTileLayout>
{
    public void Configure(EntityTypeBuilder<UserTileLayout> builder)
    {
        builder.HasKey(e => e.UserTileLayoutKey);
        builder.Property(e => e.BoardKey)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(e => e.TileOrderJson)
            .HasMaxLength(2000)
            .IsRequired();
        builder.Property(e => e.HiddenTilesJson)
            .HasMaxLength(2000)
            .IsRequired()
            .HasDefaultValue("[]");
        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserKey)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => new { e.UserKey, e.BoardKey }).IsUnique();
    }
}

internal sealed class WaitlistEntryConfiguration : IEntityTypeConfiguration<WaitlistEntry>
{
    public void Configure(EntityTypeBuilder<WaitlistEntry> builder)
    {
        builder.HasKey(e => e.WaitlistEntryKey);
        builder.Ignore(e => e.ClaimedSeniorBranches);
        builder.Property(e => e.Stanytsia)
            .HasMaxLength(120);
        builder.Property(e => e.RegionOrCountry)
            .HasMaxLength(120);
        builder.Property(e => e.KraiCode)
            .HasMaxLength(8);
        builder.HasOne<Krai>()
            .WithMany()
            .HasForeignKey(e => e.KraiCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(e => e.VerificationStatus)
            .HasConversion<string>();
        builder.Property(e => e.Source)
            .HasConversion<string>();
        builder.HasIndex(e => e.Email).IsUnique();
        // The kurin a founder's approval opened; it goes with the kurin, not with the entry.
        builder.HasOne<Kurin>()
            .WithMany()
            .HasForeignKey(e => e.FoundedKurinKey)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
