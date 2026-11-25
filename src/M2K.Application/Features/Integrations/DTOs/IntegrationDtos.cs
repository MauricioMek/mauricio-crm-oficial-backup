using M2K.Domain.Enums;

namespace M2K.Application.Features.Integrations.DTOs;

public record IntegrationConnectionDto(
    Guid Id,
    string Name,
    IntegrationProvider Provider,
    string WebhookToken,
    string? BaseUrl,
    string? ConfigJson,
    IntegrationStatus Status,
    DateTimeOffset? LastSyncAtUtc,
    string? LastErrorMessage,
    DateTimeOffset CreatedAtUtc);

public record WebhookProcessingResultDto(
    bool Success,
    string Message,
    Guid? LogId = null);
