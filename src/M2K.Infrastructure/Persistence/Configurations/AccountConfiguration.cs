using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Email)
            .HasMaxLength(256)
            .IsRequired();

        builder.HasIndex(a => a.Email)
            .IsUnique();

        builder.Property(a => a.DisplayName)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(a => a.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(a => a.PlatformRole)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(a => a.PasswordHash)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(a => a.PasswordSalt)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(a => a.PasswordIterations)
            .IsRequired();

        builder.Property(a => a.SecurityStamp)
            .HasMaxLength(100);

        builder.Property(a => a.CreatedBy).HasMaxLength(256);
        builder.Property(a => a.UpdatedBy).HasMaxLength(256);

        builder.HasMany(a => a.Memberships)
            .WithOne(m => m.Account)
            .HasForeignKey(m => m.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Sessions)
            .WithOne(s => s.Account)
            .HasForeignKey(s => s.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
