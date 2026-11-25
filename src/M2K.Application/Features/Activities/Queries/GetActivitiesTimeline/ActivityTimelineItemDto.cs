using M2K.Domain.Enums;

namespace M2K.Application.Features.Activities.Queries.GetActivitiesTimeline;

public record ActivityTimelineItemDto(
    Guid Id,
    ActivityType Type,
    string Title,
    string? Description,
    DateTimeOffset OccurredAt,
    Guid? LeadId,
    Guid? ContactId,
    Guid? OpportunityId,
    Guid? OrganizationId,
    DateTimeOffset CreatedAtUtc);
