using M2K.Application.Features.Cash;
using M2K.Application.Features.Reports.Queries.GetDailySalesReport;
using M2K.Application.Features.Reports.Queries.GetMonthlySalesSummary;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.Infrastructure.Persistence;
using M2K.UnitTests.Common.TestBuilders;
using Xunit;

namespace M2K.UnitTests.Features.Reports;

public class DailySalesReportTests
{
    private static ApplicationDbContext DbFor(Guid tenantId, string dbName) =>
        TestDbContextFactory.Create(new TestTenantContext().AsOwner(tenantId), dbName);

    [Fact]
    public async Task GetDailySalesReport_CalculatesTotalSales_AverageTicket_Freight_ProductsAndServicesSplit_AndPaymentMethods()
    {
        var tenantId = Guid.NewGuid();
        using var db = DbFor(tenantId, Guid.NewGuid().ToString());
        var today = CashMappingExtensions.GetTodayBrasilia();

        // 1. Delivery product order: 100 products + 15 freight = 115 total (Paid via Pix)
        var order1 = new CustomerOrder(
            tenantId, null, "Cliente Delivery", "11999990001", "delivery",
            115.00m, "BRL", "2x Burger — 100,00 BRL", 2,
            "Entrega: Rua A, 10", "Pix", null, null, null, deliveryFreightAmount: 15.00m);
        order1.MarkAsPaid("pix", 115.00m);

        // 2. Pickup product order: 85 total (Paid via Credit Card)
        var order2 = new CustomerOrder(
            tenantId, null, "Cliente Balcão", "11999990002", "pickup",
            85.00m, "BRL", "1x Combo Família — 85,00 BRL", 1,
            "Retirada na unidade", "Cartão Crédito", null, null, null, deliveryFreightAmount: 0m);
        order2.MarkAsPaid("credit_card", 85.00m);

        // 3. Service appointment: 200 total (Pending payment)
        var order3 = new CustomerOrder(
            tenantId, null, "Paciente Clínica", "11999990003", "service",
            200.00m, "BRL", "1x Consulta Especializada — 200,00 BRL", 1,
            "Atendimento presencial", "Pix", null, DateTimeOffset.UtcNow.AddHours(2), "Presencial");

        // 4. Cancelled order: 50 total (Should not inflate sales or freight)
        var order4 = new CustomerOrder(
            tenantId, null, "Cliente Cancelado", "11999990004", "delivery",
            50.00m, "BRL", "1x Item — 40,00 BRL", 1,
            "Entrega", "Dinheiro", null, null, null, deliveryFreightAmount: 10.00m);
        order4.MoveTo(OrderStatus.Cancelled, DateTimeOffset.UtcNow);

        db.CustomerOrders.AddRange(order1, order2, order3, order4);
        await db.SaveChangesAsync();

        var handler = new GetDailySalesReportQueryHandler(db);
        var result = await handler.Handle(new GetDailySalesReportQuery(today), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var report = result.Value!;

        Assert.Equal(today.ToString("yyyy-MM-dd"), report.ReferenceDate);
        Assert.Equal(4, report.OrdersSubmittedCount);
        Assert.Equal(3, report.OrdersCount);
        Assert.Equal(2, report.PaidOrdersCount);
        Assert.Equal(1, report.PendingOrdersCount);
        Assert.Equal(1, report.CancelledOrdersCount);

        Assert.Equal(400.00m, report.TotalSalesAmount);
        Assert.Equal(200.00m, report.PaidAmount);
        Assert.Equal(200.00m, report.PendingAmount);
        Assert.Equal(50.00m, report.CancelledAmount);

        Assert.Equal(15.00m, report.DeliveryFreightAmount);
        Assert.Equal(200.00m, report.ServicesTotal);
        Assert.Equal(185.00m, report.ProductsTotal); // 400 total - 200 services - 15 freight

        // Zero Paper average ticket formula: TotalSalesAmount / PaidOrdersCount = 400 / 2 = 200.00
        Assert.Equal(200.00m, report.AverageTicket);

        Assert.Equal(2, report.PaymentMethods.Count);
        Assert.Contains(report.PaymentMethods, m => m.Method == "pix" && m.Amount == 115.00m && m.OrdersCount == 1 && m.Percentage == 57.5m);
        Assert.Contains(report.PaymentMethods, m => m.Method == "credit_card" && m.Amount == 85.00m && m.OrdersCount == 1 && m.Percentage == 42.5m);

        Assert.Equal(4, report.Orders.Count);
    }

    [Fact]
    public async Task GetDailySalesReport_ExtractsFreightFromFulfillmentText_WhenExplicitFreightIsZero()
    {
        var tenantId = Guid.NewGuid();
        using var db = DbFor(tenantId, Guid.NewGuid().ToString());
        var today = CashMappingExtensions.GetTodayBrasilia();

        var order = new CustomerOrder(
            tenantId, null, "Cliente Catalogo", "11988887777", "delivery",
            68.50m, "BRL", "1x Pizza — 50,00 BRL", 1,
            "Entrega: Av Paulista, 1000 - Bela Vista, São Paulo - CEP 01310-100 (frete 18.50 BRL)",
            "Pix", null, null, null);
        order.MarkAsPaid("pix");

        db.CustomerOrders.Add(order);
        await db.SaveChangesAsync();

        var handler = new GetDailySalesReportQueryHandler(db);
        var result = await handler.Handle(new GetDailySalesReportQuery(today), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(18.50m, result.Value!.DeliveryFreightAmount);
        Assert.Equal(50.00m, result.Value.ProductsTotal);
    }

    [Fact]
    public async Task GetMonthlySalesSummary_ConsolidatesDailyTotalsForMonth()
    {
        var tenantId = Guid.NewGuid();
        using var db = DbFor(tenantId, Guid.NewGuid().ToString());
        var today = CashMappingExtensions.GetTodayBrasilia();

        var order = new CustomerOrder(
            tenantId, null, "Cliente Mes", "11977776666", "pickup",
            120.00m, "BRL", "2x Produto — 120,00 BRL", 2,
            "Retirada", "Dinheiro", null, null, null);
        order.MarkAsPaid("money", 120.00m);

        db.CustomerOrders.Add(order);
        await db.SaveChangesAsync();

        var handler = new GetMonthlySalesSummaryQueryHandler(db);
        var result = await handler.Handle(new GetMonthlySalesSummaryQuery(today.Year, today.Month), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var summary = result.Value!;
        Assert.Equal(today.Year, summary.Year);
        Assert.Equal(today.Month, summary.Month);
        Assert.Equal(120.00m, summary.TotalSalesAmount);
        Assert.Equal(120.00m, summary.PaidAmount);
        Assert.Equal(1, summary.OrdersCount);
        Assert.Equal(DateTime.DaysInMonth(today.Year, today.Month), summary.Days.Count);
        Assert.Contains(summary.Days, d => d.Date == today.ToString("yyyy-MM-dd") && d.TotalSalesAmount == 120.00m);
    }

    [Fact]
    public async Task GetMonthlySalesSummary_ReturnsValidationError_WhenMonthIsOutOfRange()
    {
        var tenantId = Guid.NewGuid();
        using var db = DbFor(tenantId, Guid.NewGuid().ToString());
        var handler = new GetMonthlySalesSummaryQueryHandler(db);

        var result = await handler.Handle(new GetMonthlySalesSummaryQuery(2026, 13), CancellationToken.None);

        Assert.True(result.IsFailure);
    }
}
