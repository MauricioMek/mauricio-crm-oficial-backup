namespace M2K.Application.Features.Contacts.Queries.GetContactsPaged;

public record ContactListItemDto(
    Guid Id,
    string Name,
    string? Email,
    string? Phone,
    Guid? OrganizationId,
    DateTimeOffset CreatedAtUtc);
