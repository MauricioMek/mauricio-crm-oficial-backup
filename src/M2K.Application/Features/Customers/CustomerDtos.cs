namespace M2K.Application.Features.Customers;

public record CustomerListItemDto(
    Guid Id,
    string Name,
    string? Phone,
    string? WhatsappPhone,
    string SourceChannel,
    int TotalOrders,
    decimal TotalSpent,
    DateTimeOffset LastInteractionAt,
    string StatusBadge,
    bool HasPersonalLink);

public record CustomersSummaryDto(int TotalCustomers, int NewThisWeek, int RecurringCount, decimal TotalRevenue);

public record CustomersOverviewDto(CustomersSummaryDto Summary, IReadOnlyList<CustomerListItemDto> Items);

public record CustomerAddressDto(string? ZipCode, string? Street, string? Number, string? District, string? City, string? Complement);

public record CustomerOrderDto(
    Guid Id,
    string Kind,
    DateTimeOffset At,
    string Title,
    decimal Amount,
    string Currency,
    string Status,
    IReadOnlyList<string> Items,
    string? Payment,
    DateTimeOffset? ScheduledFor);

public record CustomerHistoryDto(
    Guid Id,
    string Name,
    string? Email,
    string? Phone,
    string? WhatsappPhone,
    string SourceChannel,
    bool HasPersonalLink,
    CustomerAddressDto? Address,
    string? PreferenceNotes,
    int TotalOrders,
    decimal TotalSpent,
    string StatusBadge,
    DateTimeOffset FirstContactAt,
    IReadOnlyList<CustomerOrderDto> Orders);
