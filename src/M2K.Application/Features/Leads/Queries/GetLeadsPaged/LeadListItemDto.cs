using M2K.Domain.Enums;

namespace M2K.Application.Features.Leads.Queries.GetLeadsPaged;

public record LeadListItemDto(
    Guid Id,
    string Name,
    string? Email,
    string? Phone,
    string? CompanyName,
    LeadStatus Status,
    DateTimeOffset CreatedAtUtc,
    string? Source = null);
