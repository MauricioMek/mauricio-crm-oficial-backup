using M2K.Domain.Enums;

namespace M2K.Application.Features.Leads.Queries.GetLeadById;

public record LeadDetailDto(
    Guid Id,
    string Name,
    string? Email,
    string? Phone,
    string? CompanyName,
    LeadStatus Status,
    string? Notes,
    DateTimeOffset CreatedAtUtc,
    string? Source = null,
    IReadOnlyList<LeadMessageDto>? Messages = null);

public record LeadMessageDto(Guid Id, string Channel, string Direction, string Body, DateTimeOffset CreatedAtUtc);
