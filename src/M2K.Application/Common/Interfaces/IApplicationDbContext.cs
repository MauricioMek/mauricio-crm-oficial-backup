using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace M2K.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the persistence layer, exposed to the Application layer so it
/// never depends on Infrastructure/EF Core implementation details directly.
/// Add a DbSet here as each business module is introduced.
/// </summary>
public interface IApplicationDbContext
{
    string DatabaseProvider { get; }
    DbSet<Tenant> Tenants { get; }
    DbSet<Account> Accounts { get; }
    DbSet<TenantMembership> Memberships { get; }
    DbSet<UserSession> Sessions { get; }
    DbSet<AdminPasswordResetCode> AdminPasswordResetCodes { get; }

    // CRM Domain
    DbSet<Lead> Leads { get; }
    DbSet<Pipeline> Pipelines { get; }
    DbSet<PipelineStage> PipelineStages { get; }
    DbSet<Opportunity> Opportunities { get; }
    DbSet<Contact> Contacts { get; }
    DbSet<Organization> Organizations { get; }
    DbSet<Activity> Activities { get; }

    // Scheduling Domain (Module 3)
    DbSet<CrmTask> Tasks { get; }
    DbSet<CalendarEvent> CalendarEvents { get; }

    // Forms & Capture Domain (Module 5)
    DbSet<CrmForm> Forms { get; }
    DbSet<FormSubmission> FormSubmissions { get; }

    // Products & Services Domain (Module 8)
    DbSet<Product> Products { get; }
    DbSet<ProductCategory> ProductCategories { get; }
    DbSet<OpportunityProductItem> OpportunityProductItems { get; }

    // Files & Documents Domain (Module 9)
    DbSet<CrmAttachment> Attachments { get; }

    // CRM Customization Domain (Module 11)
    DbSet<CustomFieldDefinition> CustomFieldDefinitions { get; }
    DbSet<CustomFieldValue> CustomFieldValues { get; }

    // Users, Teams & Permissions Domain (Module 12)
    DbSet<Team> Teams { get; }
    DbSet<TeamMember> TeamMembers { get; }

    // Communication Domain (Module 4)
    DbSet<CommunicationMessage> CommunicationMessages { get; }
    DbSet<MessageTemplate> MessageTemplates { get; }

    // Integrations Domain (Module 13)
    DbSet<IntegrationConnection> IntegrationConnections { get; }
    DbSet<WebhookEventLog> WebhookEventLogs { get; }

    // Automation Domain (Module 6)
    DbSet<CrmOutboxMessage> OutboxMessages { get; }
    DbSet<AutomationRule> AutomationRules { get; }

    // AI Domain (Module 7)
    DbSet<AiInteractionLog> AiInteractionLogs { get; }
    DbSet<DeliveryDistanceCache> DeliveryDistanceCaches { get; }
    DbSet<CustomerPersonalLink> CustomerPersonalLinks { get; }
    DbSet<CustomerProfile> CustomerProfiles { get; }
    DbSet<CustomerOrder> CustomerOrders { get; }
    DbSet<TenantMessageUsage> TenantMessageUsages { get; }
    DbSet<AttendanceSession> AttendanceSessions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
