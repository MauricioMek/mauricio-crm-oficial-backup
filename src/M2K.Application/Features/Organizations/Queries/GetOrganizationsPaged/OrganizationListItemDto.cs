namespace M2K.Application.Features.Organizations.Queries.GetOrganizationsPaged;

public record OrganizationListItemDto(
    Guid Id,
    string Name,
    string? Industry,
    string? Website,
    DateTimeOffset CreatedAtUtc);
