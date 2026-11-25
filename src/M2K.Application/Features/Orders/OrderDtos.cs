using M2K.Domain.Enums;

namespace M2K.Application.Features.Orders;

public record OrderDto(
    Guid Id,
    string Code,
    Guid? LeadId,
    string CustomerName,
    string? Phone,
    string? WhatsappPhone,
    string Kind,
    string Status,
    decimal Total,
    string Currency,
    IReadOnlyList<string> Items,
    int ItemCount,
    string? FulfillmentText,
    string? PaymentLabel,
    string? Notes,
    DateTimeOffset? ScheduledAt,
    string? ServiceModality,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset StatusChangedAtUtc);

public record OrdersSummaryDto(int Received, int Preparing, int Ready, int Completed, int Cancelled);

public record OrdersBoardDto(IReadOnlyList<OrderDto> Items, OrdersSummaryDto Summary);

public static class OrderStatusNames
{
    public static string ToName(OrderStatus status) => status switch
    {
        OrderStatus.Received => "received",
        OrderStatus.Preparing => "preparing",
        OrderStatus.Ready => "ready",
        OrderStatus.Completed => "completed",
        _ => "cancelled"
    };

    public static bool TryParse(string? name, out OrderStatus status)
    {
        switch ((name ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "received": status = OrderStatus.Received; return true;
            case "preparing": status = OrderStatus.Preparing; return true;
            case "ready": status = OrderStatus.Ready; return true;
            case "completed": status = OrderStatus.Completed; return true;
            case "cancelled": status = OrderStatus.Cancelled; return true;
            default: status = OrderStatus.Received; return false;
        }
    }
}
