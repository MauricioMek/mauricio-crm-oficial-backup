using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Cash;
using M2K.Application.Features.Reports.DTOs;
using M2K.Application.Features.Reports.Queries.GetDailySalesReport;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Reports.Queries.GetMonthlySalesSummary;

public sealed record GetMonthlySalesSummaryQuery(int? Year = null, int? Month = null)
    : IRequest<OperationResult<MonthlySalesSummaryDto>>;

public sealed class GetMonthlySalesSummaryQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetMonthlySalesSummaryQuery, OperationResult<MonthlySalesSummaryDto>>
{
    private static readonly TimeSpan BrasiliaOffset = TimeSpan.FromHours(-3);

    public async Task<OperationResult<MonthlySalesSummaryDto>> Handle(
        GetMonthlySalesSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var today = CashMappingExtensions.GetTodayBrasilia();
        var year = request.Year ?? today.Year;
        var month = request.Month ?? today.Month;

        if (month is < 1 or > 12 || year is < 2000 or > 2100)
        {
            return OperationResult<MonthlySalesSummaryDto>.Failure(
                OperationError.Validation("Ano ou mês inválido para consulta do resumo mensal."));
        }

        var firstDay = new DateOnly(year, month, 1);
        var nextMonthFirstDay = firstDay.AddMonths(1);

        var (startUtc, _, _) = CashMappingExtensions.GetDayUtcRange(firstDay);
        var (endUtc, _, _) = CashMappingExtensions.GetDayUtcRange(nextMonthFirstDay);

        var orders = await db.CustomerOrders
            .AsNoTracking()
            .Where(o => o.CreatedAtUtc >= startUtc && o.CreatedAtUtc < endUtc)
            .ToListAsync(cancellationToken);

        var byDay = orders
            .GroupBy(o => DateOnly.FromDateTime(o.CreatedAtUtc.ToOffset(BrasiliaOffset).DateTime))
            .ToDictionary(g => g.Key, g => (IReadOnlyList<CustomerOrder>)g.ToList());

        var daysInMonth = DateTime.DaysInMonth(year, month);
        var daySummaries = new List<MonthlySalesDaySummaryDto>(daysInMonth);

        for (var d = 1; d <= daysInMonth; d++)
        {
            var date = new DateOnly(year, month, d);
            var dayOrders = byDay.TryGetValue(date, out var list) ? list : [];
            var daily = GetDailySalesReportQueryHandler.BuildDailyReport(date, dayOrders);

            daySummaries.Add(new MonthlySalesDaySummaryDto(
                daily.ReferenceDate,
                daily.OrdersCount,
                daily.PaidOrdersCount,
                daily.CancelledOrdersCount,
                daily.TotalSalesAmount,
                daily.PaidAmount,
                daily.PendingAmount,
                daily.DeliveryFreightAmount,
                daily.ServicesTotal,
                daily.ProductsTotal,
                daily.AverageTicket));
        }

        var totalOrdersCount = daySummaries.Sum(x => x.OrdersCount);
        var totalPaidOrdersCount = daySummaries.Sum(x => x.PaidOrdersCount);
        var totalCancelledCount = daySummaries.Sum(x => x.CancelledOrdersCount);
        var totalSalesAmount = decimal.Round(daySummaries.Sum(x => x.TotalSalesAmount), 2);
        var totalPaidAmount = decimal.Round(daySummaries.Sum(x => x.PaidAmount), 2);
        var totalPendingAmount = decimal.Round(daySummaries.Sum(x => x.PendingAmount), 2);
        var totalFreightAmount = decimal.Round(daySummaries.Sum(x => x.DeliveryFreightAmount), 2);
        var totalServicesAmount = decimal.Round(daySummaries.Sum(x => x.ServicesTotal), 2);
        var totalProductsAmount = decimal.Round(daySummaries.Sum(x => x.ProductsTotal), 2);
        var avgTicket = totalPaidOrdersCount > 0
            ? decimal.Round(totalSalesAmount / totalPaidOrdersCount, 2)
            : 0m;

        var summary = new MonthlySalesSummaryDto(
            year,
            month,
            totalOrdersCount,
            totalPaidOrdersCount,
            totalCancelledCount,
            totalSalesAmount,
            totalPaidAmount,
            totalPendingAmount,
            totalFreightAmount,
            totalServicesAmount,
            totalProductsAmount,
            avgTicket,
            daySummaries);

        return OperationResult<MonthlySalesSummaryDto>.Success(summary);
    }
}
