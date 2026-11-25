using M2K.Domain.Enums;

namespace M2K.Application.Features.Calendar.DTOs;

public record CalendarEventSummaryDto(
    Guid Id,
    string Title,
    string? Description,
    CalendarEventType Type,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    Guid? OrganizerId,
    bool IsCancelled,
    Guid? LeadId,
    Guid? ContactId,
    Guid? OpportunityId,
    Guid? OrganizationId,
    DateTimeOffset CreatedAtUtc,
    string? LeadName = null,
    string? OpportunityTitle = null,
    decimal? OpportunityAmount = null,
    string? OpportunityCurrency = null);

public record CalendarEventDetailDto(
    Guid Id,
    string Title,
    string? Description,
    CalendarEventType Type,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    Guid? OrganizerId,
    bool IsCancelled,
    Guid? LeadId,
    Guid? ContactId,
    Guid? OpportunityId,
    Guid? OrganizationId,
    DateTimeOffset CreatedAtUtc,
    string? CreatedBy,
    DateTimeOffset? UpdatedAtUtc,
    string? UpdatedBy,
    string? LeadName = null,
    string? LeadPhone = null,
    string? OpportunityTitle = null,
    decimal? OpportunityAmount = null,
    string? OpportunityCurrency = null);
