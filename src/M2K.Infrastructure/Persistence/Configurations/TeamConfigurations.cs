using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace M2K.Infrastructure.Persistence.Configurations;

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("crm_teams");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(t => t.Description)
            .HasMaxLength(1000);

        builder.Property(t => t.IsActive)
            .IsRequired();

        builder.HasIndex(t => new { t.TenantId, t.Name })
            .IsUnique();
    }
}

public class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> builder)
    {
        builder.ToTable("crm_team_members");

        builder.HasKey(tm => tm.Id);

        builder.Property(tm => tm.TeamId)
            .IsRequired();

        builder.Property(tm => tm.AccountId)
            .IsRequired();

        builder.HasIndex(tm => new { tm.TenantId, tm.TeamId, tm.AccountId })
            .IsUnique();

        builder.HasOne(tm => tm.Team)
            .WithMany()
            .HasForeignKey(tm => tm.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(tm => tm.Account)
            .WithMany()
            .HasForeignKey(tm => tm.AccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
