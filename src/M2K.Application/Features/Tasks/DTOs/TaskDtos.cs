using M2K.Domain.Enums;

namespace M2K.Application.Features.Tasks.DTOs;

public record TaskSummaryDto(
    Guid Id,
    string Title,
    string? Description,
    CrmTaskStatus Status,
    TaskPriority Priority,
    DateTimeOffset DueAt,
    Guid? AssignedToId,
    bool IsCompleted,
    DateTimeOffset? CompletedAt,
    Guid? LeadId,
    Guid? ContactId,
    Guid? OpportunityId,
    Guid? OrganizationId,
    DateTimeOffset CreatedAtUtc);

public record TaskDetailDto(
    Guid Id,
    string Title,
    string? Description,
    CrmTaskStatus Status,
    TaskPriority Priority,
    DateTimeOffset DueAt,
    Guid? AssignedToId,
    bool IsCompleted,
    DateTimeOffset? CompletedAt,
    Guid? LeadId,
    Guid? ContactId,
    Guid? OpportunityId,
    Guid? OrganizationId,
    DateTimeOffset CreatedAtUtc,
    string? CreatedBy,
    DateTimeOffset? UpdatedAtUtc,
    string? UpdatedBy);
