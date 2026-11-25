using M2K.Domain.Enums;

namespace M2K.Application.Features.Opportunities.Queries.GetOpportunitiesPaged;

public record OpportunityListItemDto(
    Guid Id,
    string Name,
    decimal Amount,
    string Currency,
    OpportunityStatus Status,
    Guid PipelineId,
    Guid PipelineStageId,
    Guid? LeadId,
    Guid? ContactId,
    Guid? OrganizationId,
    DateTimeOffset CreatedAtUtc);
