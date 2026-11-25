using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class CustomerOrderConfiguration : IEntityTypeConfiguration<CustomerOrder>
{
    public void Configure(EntityTypeBuilder<CustomerOrder> builder)
    {
        builder.ToTable("crm_orders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CustomerPhone).HasMaxLength(40).IsRequired();
        builder.Property(x => x.Kind).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.Total).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired();
        builder.Property(x => x.ItemsText).HasMaxLength(CustomerOrder.MaxTextLength).IsRequired();
        builder.Property(x => x.FulfillmentText).HasMaxLength(CustomerOrder.MaxTextLength);
        builder.Property(x => x.PaymentLabel).HasMaxLength(120);
        builder.Property(x => x.PaymentStatus).HasMaxLength(30).HasDefaultValue("Pending").IsRequired();
        builder.Property(x => x.PaymentMethod).HasMaxLength(40);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
        builder.Property(x => x.PaidAtUtc);
        builder.Property(x => x.DeliveryFreightAmount).HasPrecision(18, 2).HasDefaultValue(0m).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(CustomerOrder.MaxTextLength);
        builder.Property(x => x.ServiceModality).HasMaxLength(30);
        builder.Property(x => x.CreatedBy).HasMaxLength(256);
        builder.Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.HasIndex(x => new { x.TenantId, x.Status });
        builder.HasIndex(x => new { x.TenantId, x.CreatedAtUtc });
        builder.HasIndex(x => x.LeadId);
    }
}
