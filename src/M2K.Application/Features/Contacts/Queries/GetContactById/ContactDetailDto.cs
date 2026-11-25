namespace M2K.Application.Features.Contacts.Queries.GetContactById;

public record ContactDetailDto(
    Guid Id,
    string Name,
    string? Email,
    string? Phone,
    Guid? OrganizationId,
    string? OrganizationName,
    IReadOnlyList<ContactOpportunitySummaryDto> Opportunities,
    IReadOnlyList<ContactActivitySummaryDto> RecentActivities,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public record ContactOpportunitySummaryDto(Guid Id, string Name, decimal Amount, string Currency, string Status);
public record ContactActivitySummaryDto(Guid Id, string Type, string Title, string? Description, DateTimeOffset OccurredAt);
