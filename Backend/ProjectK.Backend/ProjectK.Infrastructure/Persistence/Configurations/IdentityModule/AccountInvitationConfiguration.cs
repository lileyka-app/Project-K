using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectK.Common.Entities.IdentityModule;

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
