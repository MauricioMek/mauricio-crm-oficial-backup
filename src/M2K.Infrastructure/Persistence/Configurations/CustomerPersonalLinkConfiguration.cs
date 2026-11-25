using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class CustomerPersonalLinkConfiguration : IEntityTypeConfiguration<CustomerPersonalLink>
{
    public void Configure(EntityTypeBuilder<CustomerPersonalLink> builder)
    {
        builder.ToTable("customer_personal_links");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PhoneKey).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(11).IsRequired();
        builder.Property(x => x.Code).HasMaxLength(12).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(120);
        builder.Property(x => x.LastZipCode).HasMaxLength(8);
        builder.Property(x => x.LastStreet).HasMaxLength(160);
        builder.Property(x => x.LastNumber).HasMaxLength(20);
        builder.Property(x => x.LastDistrict).HasMaxLength(80);
        builder.Property(x => x.LastCity).HasMaxLength(80);
        builder.Property(x => x.LastComplement).HasMaxLength(80);
        builder.Property(x => x.ConsentSource).HasMaxLength(40);
        builder.HasIndex(x => new { x.TenantId, x.PhoneKey }).IsUnique();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.TenantId);
    }
}
