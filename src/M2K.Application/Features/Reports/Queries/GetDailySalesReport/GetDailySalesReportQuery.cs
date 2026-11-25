using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Cash;
using M2K.Application.Features.Reports.DTOs;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Reports.Queries.GetDailySalesReport;

public sealed record GetDailySalesReportQuery(DateOnly? Date = null) : IRequest<OperationResult<DailySalesReportDto>>;

public sealed class GetDailySalesReportQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDailySalesReportQuery, OperationResult<DailySalesReportDto>>
{
    public async Task<OperationResult<DailySalesReportDto>> Handle(
        GetDailySalesReportQuery request,
        CancellationToken cancellationToken)
    {
        var targetDate = request.Date ?? CashMappingExtensions.GetTodayBrasilia();
        var (startUtc, endUtc, _) = CashMappingExtensions.GetDayUtcRange(targetDate);

        var orders = await db.CustomerOrders
            .AsNoTracking()
            .Where(o => o.CreatedAtUtc >= startUtc && o.CreatedAtUtc < endUtc)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var report = BuildDailyReport(targetDate, orders);
        return OperationResult<DailySalesReportDto>.Success(report);
    }

    public static DailySalesReportDto BuildDailyReport(DateOnly referenceDate, IReadOnlyList<CustomerOrder> orders)
    {
        var cancelledOrders = orders
            .Where(o => o.Status == OrderStatus.Cancelled)
            .ToList();

        var nonCancelledOrders = orders
            .Where(o => o.Status != OrderStatus.Cancelled)
            .ToList();

        var paidOrders = nonCancelledOrders
            .Where(o => string.Equals(o.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var pendingOrders = nonCancelledOrders
            .Where(o => !string.Equals(o.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var ordersSubmittedCount = orders.Count;
        var ordersCount = nonCancelledOrders.Count;
        var paidOrdersCount = paidOrders.Count;
        var pendingOrdersCount = pendingOrders.Count;
        var cancelledOrdersCount = cancelledOrders.Count;

        var totalSalesAmount = decimal.Round(nonCancelledOrders.Sum(o => o.Total), 2);
        var paidAmount = decimal.Round(paidOrders.Sum(o => o.PaidAmount ?? o.Total), 2);
        var pendingAmount = decimal.Round(pendingOrders.Sum(o => o.Total), 2);
        var cancelledAmount = decimal.Round(cancelledOrders.Sum(o => o.Total), 2);

        var deliveryFreightAmount = decimal.Round(nonCancelledOrders.Sum(o => o.GetEffectiveFreight()), 2);
        var servicesTotal = decimal.Round(
            nonCancelledOrders
                .Where(o => string.Equals(o.Kind, "service", StringComparison.OrdinalIgnoreCase))
                .Sum(o => o.Total),
            2);
        var productsTotal = decimal.Round(Math.Max(0m, totalSalesAmount - servicesTotal - deliveryFreightAmount), 2);

        var averageTicket = paidOrdersCount > 0
            ? decimal.Round(totalSalesAmount / paidOrdersCount, 2)
            : 0m;

        var paymentMethods = BuildPaymentMethodSummaries(paidOrders, paidAmount);

        var orderRows = orders
            .OrderByDescending(o => o.CreatedAtUtc)
            .Select(o =>
            {
                var method = CustomerOrder.NormalizePaymentMethod(o.PaymentMethod ?? o.PaymentLabel);
                var label = !string.IsNullOrWhiteSpace(o.PaymentLabel)
                    ? o.PaymentLabel
                    : CustomerOrder.FormatPaymentLabel(method);
                var items = (o.ItemsText ?? string.Empty)
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                return new DailySalesOrderRowDto(
                    o.Id,
                    o.Id.ToString("N")[..6].ToUpperInvariant(),
                    o.CustomerName,
                    o.CustomerPhone,
                    o.Kind,
                    o.Status.ToString(),
                    o.PaymentStatus,
                    method,
                    label,
                    o.Total,
                    o.PaidAmount ?? (string.Equals(o.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase) ? o.Total : 0m),
                    o.GetEffectiveFreight(),
                    items,
                    o.CreatedAtUtc);
            })
            .ToList();

        return new DailySalesReportDto(
            referenceDate.ToString("yyyy-MM-dd"),
            ordersSubmittedCount,
            ordersCount,
            paidOrdersCount,
            pendingOrdersCount,
            cancelledOrdersCount,
            totalSalesAmount,
            paidAmount,
            pendingAmount,
            cancelledAmount,
            averageTicket,
            deliveryFreightAmount,
            servicesTotal,
            productsTotal,
            paymentMethods,
            orderRows);
    }

    private static IReadOnlyList<DailySalesPaymentMethodDto> BuildPaymentMethodSummaries(
        IReadOnlyList<CustomerOrder> paidOrders,
        decimal totalPaidAmount)
    {
        if (paidOrders.Count == 0)
            return [];

        return paidOrders
            .GroupBy(o => CustomerOrder.NormalizePaymentMethod(o.PaymentMethod ?? o.PaymentLabel))
            .OrderByDescending(g => g.Sum(x => x.PaidAmount ?? x.Total))
            .ThenBy(g => g.Key)
            .Select(g =>
            {
                var amount = decimal.Round(g.Sum(x => x.PaidAmount ?? x.Total), 2);
                var pct = totalPaidAmount > 0m
                    ? decimal.Round(amount / totalPaidAmount * 100m, 1)
                    : 0m;
                return new DailySalesPaymentMethodDto(
                    g.Key,
                    CustomerOrder.FormatPaymentLabel(g.Key),
                    amount,
                    g.Count(),
                    pct);
            })
            .ToList();
    }
}
