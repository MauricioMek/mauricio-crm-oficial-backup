using System.Linq.Expressions;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Common;
using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace M2K.Infrastructure.Persistence;

/// <summary>
/// EF Core context and the single implementation of <see cref="IApplicationDbContext"/>.
/// Applies a global query filter that scopes every <see cref="ITenantEntity"/> to
/// the current tenant, and stamps TenantId on new tenant-scoped entities.
/// </summary>
public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    ITenantContext tenantContext) : DbContext(options), IApplicationDbContext
{
    public string DatabaseProvider => Database.ProviderName ?? "Unknown";
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<TenantMembership> Memberships => Set<TenantMembership>();
    public DbSet<UserSession> Sessions => Set<UserSession>();
    public DbSet<AdminPasswordResetCode> AdminPasswordResetCodes => Set<AdminPasswordResetCode>();
    
    // CRM Domain
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Pipeline> Pipelines => Set<Pipeline>();
    public DbSet<PipelineStage> PipelineStages => Set<PipelineStage>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<CrmTask> Tasks => Set<CrmTask>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<CrmForm> Forms => Set<CrmForm>();
    public DbSet<FormSubmission> FormSubmissions => Set<FormSubmission>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<OpportunityProductItem> OpportunityProductItems => Set<OpportunityProductItem>();
    public DbSet<CrmAttachment> Attachments => Set<CrmAttachment>();
    public DbSet<CustomFieldDefinition> CustomFieldDefinitions => Set<CustomFieldDefinition>();
    public DbSet<CustomFieldValue> CustomFieldValues => Set<CustomFieldValue>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<CommunicationMessage> CommunicationMessages => Set<CommunicationMessage>();
    public DbSet<MessageTemplate> MessageTemplates => Set<MessageTemplate>();
    public DbSet<IntegrationConnection> IntegrationConnections => Set<IntegrationConnection>();
    public DbSet<WebhookEventLog> WebhookEventLogs => Set<WebhookEventLog>();
    public DbSet<CrmOutboxMessage> OutboxMessages => Set<CrmOutboxMessage>();
    public DbSet<AutomationRule> AutomationRules => Set<AutomationRule>();
    public DbSet<AiInteractionLog> AiInteractionLogs => Set<AiInteractionLog>();
    public DbSet<DeliveryDistanceCache> DeliveryDistanceCaches => Set<DeliveryDistanceCache>();
    public DbSet<CustomerPersonalLink> CustomerPersonalLinks => Set<CustomerPersonalLink>();
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<CustomerOrder> CustomerOrders => Set<CustomerOrder>();
    public DbSet<TenantMessageUsage> TenantMessageUsages => Set<TenantMessageUsage>();
    public DbSet<AttendanceSession> AttendanceSessions => Set<AttendanceSession>();

    // Auditing
    public DbSet<M2K.Infrastructure.Auditing.AuditEventRecord> AuditEvents => Set<M2K.Infrastructure.Auditing.AuditEventRecord>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampTenant();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampTenant();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        return Database.BeginTransactionAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Apply a tenant query filter to every entity implementing ITenantEntity.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var tenantIdProperty = Expression.Property(parameter, nameof(ITenantEntity.TenantId));
                // e.TenantId == tenantContext.TenantId (evaluated per query)
                var currentTenant = Expression.Property(
                    Expression.Constant(this), nameof(CurrentTenantId));
                var body = Expression.Equal(tenantIdProperty, currentTenant);
                var lambda = Expression.Lambda(body, parameter);

                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(lambda);
            }
        }

        base.OnModelCreating(modelBuilder);
    }

    /// <summary>Exposed for the query filter expression; null when no tenant is resolved.</summary>
    private Guid CurrentTenantId => tenantContext.TenantId ?? Guid.Empty;

    private void StampTenant()
    {
        if (tenantContext.TenantId is not { } tenantId)
        {
            return;
        }

        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.TenantId == Guid.Empty)
            {
                entry.Entity.TenantId = tenantId;
            }
        }
    }
}
