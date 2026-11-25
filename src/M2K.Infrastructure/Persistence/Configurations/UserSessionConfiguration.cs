using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.TokenHash)
            .HasMaxLength(128)
            .IsRequired();

        builder.HasIndex(s => s.TokenHash)
            .IsUnique();

        builder.HasIndex(s => s.AccountId);
        builder.HasIndex(s => s.ActiveTenantId);

        builder.Property(s => s.IpAddress)
            .HasMaxLength(64);

        builder.Property(s => s.UserAgent)
            .HasMaxLength(512);

        builder.Property(s => s.CreatedBy).HasMaxLength(256);
        builder.Property(s => s.UpdatedBy).HasMaxLength(256);

        builder.HasOne(s => s.ActiveTenant)
            .WithMany()
            .HasForeignKey(s => s.ActiveTenantId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
