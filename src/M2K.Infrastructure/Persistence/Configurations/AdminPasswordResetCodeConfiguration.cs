using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class AdminPasswordResetCodeConfiguration : IEntityTypeConfiguration<AdminPasswordResetCode>
{
    public void Configure(EntityTypeBuilder<AdminPasswordResetCode> builder)
    {
        builder.ToTable("admin_password_reset_codes");
        builder.HasKey(code => code.Id);
        builder.Property(code => code.CodeHash).HasMaxLength(64).IsRequired();
        builder.Property(code => code.CodeSalt).HasMaxLength(32).IsRequired();
        builder.Property(code => code.Attempts).IsConcurrencyToken();
        builder.Property(code => code.IsUsed).IsConcurrencyToken();
        builder.HasIndex(code => new { code.AccountId, code.CreatedAtUtc });
        builder.HasOne(code => code.Account).WithMany().HasForeignKey(code => code.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
