namespace M2K.Application.Features.Organizations.Queries.GetOrganizationById;

public record OrganizationDetailDto(
    Guid Id,
    string Name,
    string? Industry,
    string? Website,
    IReadOnlyList<OrganizationContactSummaryDto> Contacts,
    IReadOnlyList<OrganizationOpportunitySummaryDto> Opportunities,
    IReadOnlyList<OrganizationActivitySummaryDto> RecentActivities,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public record OrganizationContactSummaryDto(Guid Id, string Name, string? Email, string? Phone);
public record OrganizationOpportunitySummaryDto(Guid Id, string Name, decimal Amount, string Currency, string Status);
public record OrganizationActivitySummaryDto(Guid Id, string Type, string Title, string? Description, DateTimeOffset OccurredAt);
