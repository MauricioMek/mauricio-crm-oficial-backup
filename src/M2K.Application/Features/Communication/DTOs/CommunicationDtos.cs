using M2K.Domain.Enums;

namespace M2K.Application.Features.Communication.DTOs;

public record CommunicationMessageDto(
    Guid Id,
    CommunicationChannel Channel,
    MessageDirection Direction,
    MessageDeliveryStatus Status,
    string Sender,
    string Recipient,
    string? Subject,
    string Body,
    Guid? ContactId,
    Guid? LeadId,
    Guid? OpportunityId,
    DateTimeOffset? SentAtUtc,
    DateTimeOffset? DeliveredAtUtc,
    DateTimeOffset? ReadAtUtc,
    DateTimeOffset CreatedAtUtc);

public record MessageTemplateDto(
    Guid Id,
    string Name,
    CommunicationChannel Channel,
    string? Subject,
    string Content,
    string? Category,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);
