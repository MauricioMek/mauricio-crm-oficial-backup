using M2K.Domain.Enums;

namespace M2K.Application.Features.Opportunities.Queries.GetOpportunityById;

public record OpportunityDetailDto(
    Guid Id,
    string Name,
    decimal Amount,
    string Currency,
    OpportunityStatus Status,
    Guid PipelineId,
    string? PipelineName,
    Guid PipelineStageId,
    string? StageName,
    Guid? LeadId,
    string? LeadName,
    Guid? ContactId,
    string? ContactName,
    Guid? OrganizationId,
    string? OrganizationName,
    IReadOnlyList<OpportunityActivitySummaryDto> RecentActivities,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    string? LeadPhone = null,
    string? LeadSource = null);

public record OpportunityActivitySummaryDto(Guid Id, string Type, string Title, string? Description, DateTimeOffset OccurredAt);
