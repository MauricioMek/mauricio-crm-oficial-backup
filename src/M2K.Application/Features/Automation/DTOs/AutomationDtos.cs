using M2K.Domain.Enums;

namespace M2K.Application.Features.Automation.DTOs;

public record AutomationRuleDto(
    Guid Id,
    string Name,
    string TriggerEvent,
    string? ConditionJson,
    AutomationActionType ActionType,
    string ActionConfigJson,
    bool IsEnabled,
    DateTimeOffset CreatedAtUtc);

public record OutboxMessageDto(
    Guid Id,
    string EventType,
    string Payload,
    OutboxMessageStatus Status,
    int RetryCount,
    DateTimeOffset? ProcessedAtUtc,
    string? LastError,
    DateTimeOffset CreatedAtUtc);
