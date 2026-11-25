using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("tenants");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(t => t.Slug)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(t => t.PrimaryEmail)
            .HasMaxLength(256);

        builder.Property(t => t.WhatsappNumber)
            .HasMaxLength(32);

        builder.Property(t => t.WhatsappAiEnabled)
            .HasDefaultValue(true);

        builder.Property(t => t.WhatsappAiInstructions)
            .HasMaxLength(4000);

        builder.Property(t => t.WhatsappServiceDays)
            .HasMaxLength(20);

        builder.Property(t => t.WhatsappServiceStart)
            .HasMaxLength(5);

        builder.Property(t => t.WhatsappServiceEnd)
            .HasMaxLength(5);

        builder.Property(t => t.DeliveryOriginZipCode)
            .HasMaxLength(8);

        builder.Property(t => t.DeliveryBaseFee)
            .HasPrecision(10, 2);

        builder.Property(t => t.DeliveryFranchiseKm)
            .HasPrecision(8, 2);

        builder.Property(t => t.DeliveryPricePerKm)
            .HasPrecision(10, 2);

        builder.Property(t => t.WhatsappIgnoredNumbers)
            .HasMaxLength(4000);
        builder.Property(t => t.WhatsappChannel).HasMaxLength(20).HasDefaultValue("evolution");
        builder.Property(t => t.MetaPhoneNumberId).HasMaxLength(40);
        builder.HasIndex(t => t.MetaPhoneNumberId);
        builder.Property(t => t.MessageTier1Limit).HasDefaultValue(Domain.Common.MessageQuota.DefaultTier1Limit);
        builder.Property(t => t.MessageTier1Rate).HasPrecision(10, 4).HasDefaultValue(Domain.Common.MessageQuota.DefaultTier1Rate);
        builder.Property(t => t.MessageTier2Rate).HasPrecision(10, 4).HasDefaultValue(Domain.Common.MessageQuota.DefaultTier2Rate);
        builder.Property(t => t.AllowOverquota).HasDefaultValue(true);
        builder.Property(t => t.WhatsappAiTestMode).HasDefaultValue(false);
        builder.Property(t => t.WhatsappAiTestNumbers).HasMaxLength(1000);
        builder.Property(t => t.AiWelcomeMessage).HasMaxLength(300);
        builder.Property(t => t.OwnerAlertPhone).HasMaxLength(30);
        builder.Property(t => t.EnableHumanHandoffAlerts).HasDefaultValue(true);

        builder.Property(t => t.PickupAddress)
            .HasMaxLength(300);

        builder.Property(t => t.PrimaryColorHex)
            .HasMaxLength(7)
            .HasDefaultValue("#10b981")
            .IsRequired();

        builder.Property(t => t.CatalogPrimaryColorHex)
            .HasMaxLength(7);

        builder.Property(t => t.CatalogThemeMode)
            .HasMaxLength(5);

        builder.Property(t => t.SecondaryColorHex)
            .HasMaxLength(7);

        builder.Property(t => t.LogoUrl)
            .HasMaxLength(2048);

        builder.Property(t => t.ThemeMode)
            .HasMaxLength(5)
            .HasDefaultValue("dark")
            .IsRequired();

        builder.Property(t => t.Plan)
            .HasConversion<string>()
            .HasMaxLength(50)
            .HasDefaultValue(Domain.Enums.PlanTier.Basic)
            .IsRequired();

        builder.Property(t => t.EnabledModules)
            .HasConversion<int>()
            .HasDefaultValue(Domain.Common.PlanCatalog.GetDefaultModulesForTier(Domain.Enums.PlanTier.Basic))
            .IsRequired();

        builder.HasIndex(t => t.Slug).IsUnique();

        builder.Property(t => t.CreatedBy).HasMaxLength(256);
        builder.Property(t => t.UpdatedBy).HasMaxLength(256);

        builder.HasMany(t => t.Memberships)
            .WithOne(m => m.Tenant)
            .HasForeignKey(m => m.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
