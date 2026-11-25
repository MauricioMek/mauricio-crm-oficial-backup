using M2K.Domain.Entities;
using M2K.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("crm_products");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Sku).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Category).HasMaxLength(100).IsRequired();
        builder.Property(p => p.CategoryId);
        builder.Property(p => p.Type).HasConversion<int>().IsRequired();
        builder.Property(p => p.UnitPrice).HasPrecision(18, 2).IsRequired();
        builder.Property(p => p.Currency).HasMaxLength(10).IsRequired();
        builder.Property(p => p.BillingCycle).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Description).HasColumnType("text");
        builder.Property(p => p.IsActive).IsRequired();
        builder.Property(p => p.ImageUrl).HasMaxLength(2048);
        builder.Property(p => p.AccentLabel).HasMaxLength(40);
        builder.Property(p => p.DisplayOrder).HasDefaultValue(0).IsRequired();
        builder.Property(p => p.EstimatedDurationMinutes);
        builder.Property(p => p.ServiceModalities).HasConversion<int>().HasDefaultValue(ServiceModality.None);
        builder.Property(p => p.PreparationNotes).HasMaxLength(Product.MaxPreparationNotesLength);

        builder.Property(p => p.CreatedBy).HasMaxLength(256);
        builder.Property(p => p.UpdatedBy).HasMaxLength(256);

        builder.HasIndex(p => p.TenantId);
        builder.HasIndex(p => new { p.TenantId, p.Sku }).IsUnique();
        builder.HasIndex(p => new { p.TenantId, p.Category });
        builder.HasIndex(p => new { p.TenantId, p.IsActive });
        builder.HasIndex(p => new { p.TenantId, p.DisplayOrder });
        builder.HasIndex(p => p.CategoryId);
        builder.HasOne<ProductCategory>().WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class ProductCategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
{
    public void Configure(EntityTypeBuilder<ProductCategory> builder)
    {
        builder.ToTable("crm_product_categories");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.Name).HasMaxLength(ProductCategory.MaxNameLength).IsRequired();
        builder.Property(c => c.ImageUrl).HasMaxLength(ProductCategory.MaxImageUrlLength);
        builder.Property(c => c.DisplayOrder).HasDefaultValue(0).IsRequired();
        builder.Property(c => c.IsActive).IsRequired();
        builder.Property(c => c.CreatedBy).HasMaxLength(256);
        builder.Property(c => c.UpdatedBy).HasMaxLength(256);
        builder.HasIndex(c => c.TenantId);
        builder.HasIndex(c => new { c.TenantId, c.Name }).IsUnique();
        builder.HasIndex(c => new { c.TenantId, c.DisplayOrder });
    }
}

public sealed class OpportunityProductItemConfiguration : IEntityTypeConfiguration<OpportunityProductItem>
{
    public void Configure(EntityTypeBuilder<OpportunityProductItem> builder)
    {
        builder.ToTable("crm_opportunity_items");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.OpportunityId).IsRequired();
        builder.Property(i => i.ProductId).IsRequired();
        builder.Property(i => i.Quantity).HasPrecision(18, 4).IsRequired();
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2).IsRequired();
        builder.Property(i => i.Currency).HasMaxLength(10).IsRequired();
        builder.Property(i => i.Notes).HasColumnType("text");

        builder.Property(i => i.CreatedBy).HasMaxLength(256);
        builder.Property(i => i.UpdatedBy).HasMaxLength(256);

        builder.HasIndex(i => i.TenantId);
        builder.HasIndex(i => new { i.TenantId, i.OpportunityId });
        builder.HasIndex(i => new { i.TenantId, i.ProductId });
    }
}
