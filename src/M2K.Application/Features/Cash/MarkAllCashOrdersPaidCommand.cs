using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Cash;

public record MarkAllCashOrdersPaidCommand(
    DateOnly? Date = null,
    string? DefaultPaymentMethod = null) : IRequest<OperationResult<MarkAllPaidResultDto>>;

public class MarkAllCashOrdersPaidCommandHandler(IApplicationDbContext db)
    : IRequestHandler<MarkAllCashOrdersPaidCommand, OperationResult<MarkAllPaidResultDto>>
{
    public async Task<OperationResult<MarkAllPaidResultDto>> Handle(MarkAllCashOrdersPaidCommand request, CancellationToken cancellationToken)
    {
        var (startUtc, endUtc, dateString) = CashMappingExtensions.GetDayUtcRange(request.Date);

        var orders = await db.CustomerOrders
            .Where(o => o.CreatedAtUtc >= startUtc && o.CreatedAtUtc < endUtc)
            .Where(o => o.Status != OrderStatus.Cancelled)
            .OrderBy(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var pending = orders.Where(o => o.PaymentStatus != "Paid").ToList();
        var defaultMethod = string.IsNullOrWhiteSpace(request.DefaultPaymentMethod)
            ? "money"
            : request.DefaultPaymentMethod;

        var now = DateTimeOffset.UtcNow;
        foreach (var order in pending)
        {
            var method = !string.IsNullOrWhiteSpace(order.PaymentMethod) ? order.PaymentMethod : defaultMethod;
            order.MarkAsPaid(method, order.Total, now);
        }

        if (pending.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        var report = CashMappingExtensions.BuildReport(dateString, orders);
        return OperationResult<MarkAllPaidResultDto>.Success(new MarkAllPaidResultDto(pending.Count, report));
    }
}
