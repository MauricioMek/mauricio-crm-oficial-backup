using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public sealed class AttendanceSessionConfiguration : IEntityTypeConfiguration<AttendanceSession>
{
    public void Configure(EntityTypeBuilder<AttendanceSession> builder)
    {
        builder.ToTable("attendance_sessions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.PhoneKey).HasMaxLength(10).IsRequired();
        builder.Property(s => s.Phone).HasMaxLength(11).IsRequired();
        builder.Property(s => s.IsAiMuted).IsRequired();
        builder.Property(s => s.NeedsHumanAttention).IsRequired();
        builder.Property(s => s.CreatedBy).HasMaxLength(256);
        builder.Property(s => s.UpdatedBy).HasMaxLength(256);
        builder.HasIndex(s => new { s.TenantId, s.PhoneKey }).IsUnique();
    }
}
