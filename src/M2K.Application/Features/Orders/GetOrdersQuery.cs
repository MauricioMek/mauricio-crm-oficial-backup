using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Customers;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Orders;

/// <summary>
/// The operational belt of the current tenant: every order still in progress, plus what was finished or cancelled
/// in the last 24 hours (so the last columns are not an ever-growing archive).
/// </summary>
public record GetOrdersQuery(string? Search = null) : IRequest<OperationResult<OrdersBoardDto>>;

public class GetOrdersQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetOrdersQuery, OperationResult<OrdersBoardDto>>
{
    public static readonly TimeSpan ClosedWindow = TimeSpan.FromHours(24);

    public async Task<OperationResult<OrdersBoardDto>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
    {
        var since = DateTimeOffset.UtcNow - ClosedWindow;
        var rows = await db.CustomerOrders.AsNoTracking()
            .Where(o => o.Kind != "service")
            .Where(o => o.Status != OrderStatus.Completed && o.Status != OrderStatus.Cancelled || o.StatusChangedAtUtc >= since)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(500)
            .ToListAsync(cancellationToken);

        var summary = new OrdersSummaryDto(
            rows.Count(o => o.Status == OrderStatus.Received),
            rows.Count(o => o.Status == OrderStatus.Preparing),
            rows.Count(o => o.Status == OrderStatus.Ready),
            rows.Count(o => o.Status == OrderStatus.Completed),
            rows.Count(o => o.Status == OrderStatus.Cancelled));

        var term = request.Search?.Trim();
        var view = rows.AsEnumerable();
        if (!string.IsNullOrEmpty(term))
        {
            var digits = new string(term.Where(char.IsDigit).ToArray());
            view = view.Where(o =>
                o.CustomerName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || o.ItemsText.Contains(term, StringComparison.OrdinalIgnoreCase)
                || o.Id.ToString().StartsWith(term, StringComparison.OrdinalIgnoreCase)
                || (digits.Length >= 3 && new string(o.CustomerPhone.Where(char.IsDigit).ToArray()).Contains(digits)));
        }

        return OperationResult<OrdersBoardDto>.Success(new OrdersBoardDto(view.Select(ToDto).ToList(), summary));
    }

    internal static OrderDto ToDto(CustomerOrder o) => new(
        o.Id,
        o.Id.ToString("N")[..6].ToUpperInvariant(),
        o.LeadId,
        o.CustomerName,
        CustomerKeys.Display(o.CustomerPhone),
        CustomerKeys.WhatsappNumber(o.CustomerPhone),
        o.Kind,
        OrderStatusNames.ToName(o.Status),
        o.Total,
        o.Currency,
        o.ItemsText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        o.ItemCount,
        o.FulfillmentText,
        o.PaymentLabel,
        o.Notes,
        o.ScheduledAt,
        o.ServiceModality,
        o.CreatedAtUtc,
        o.StatusChangedAtUtc);
}
