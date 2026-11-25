using M2K.Application.Features.Cash;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.Infrastructure.Persistence;
using M2K.UnitTests.Common.TestBuilders;
using Xunit;

namespace M2K.UnitTests.Features.Cash;

public class DailyCashTests
{
    private static ApplicationDbContext DbFor(Guid tenantId, string dbName) =>
        TestDbContextFactory.Create(new TestTenantContext().AsOwner(tenantId), dbName);

    private static CustomerOrder NewOrder(Guid tenantId, string name, decimal total, string paymentLabel = "Pix") =>
        new(tenantId, null, name, "(11) 98888-7777", "pickup", total, "BRL", "1x Item", 1, null, paymentLabel, null, null, null);

    [Fact]
    public async Task GetDailyCash_CalculatesTotalsAndDividesPendingAndPaid()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());

        var order1 = NewOrder(tenant, "Cliente Pix", 100m, "Pix");
        order1.MarkAsPaid("pix", 100m);

        var order2 = NewOrder(tenant, "Cliente Dinheiro", 50m, "Dinheiro");
        order2.MarkAsPaid("money", 50m);

        var order3 = NewOrder(tenant, "Cliente Débito", 30m, "Cartão Débito");
        order3.MarkAsPaid("debit_card", 30m);

        var order4 = NewOrder(tenant, "Cliente Crédito", 80m, "Cartão Crédito");
        order4.MarkAsPaid("credit_card", 80m);

        var order5 = NewOrder(tenant, "Cliente Pendente", 120m, "Pix"); // Pending

        var orderCancelled = NewOrder(tenant, "Cliente Cancelado", 200m);
        orderCancelled.MoveTo(OrderStatus.Cancelled, DateTimeOffset.UtcNow);

        db.CustomerOrders.AddRange(order1, order2, order3, order4, order5, orderCancelled);
        await db.SaveChangesAsync();

        var handler = new GetDailyCashQueryHandler(db);
        var result = await handler.Handle(new GetDailyCashQuery(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var report = result.Value;

        Assert.Equal(1, report.PendingOrders.Count);
        Assert.Equal(4, report.PaidOrders.Count);

        Assert.Equal(100m, report.Summary.TotalPix);
        Assert.Equal(50m, report.Summary.TotalDinheiro);
        Assert.Equal(30m, report.Summary.TotalDebito);
        Assert.Equal(80m, report.Summary.TotalCredito);
        Assert.Equal(120m, report.Summary.TotalPendente);
        Assert.Equal(260m, report.Summary.TotalGeral);
    }

    [Fact]
    public async Task PayCashOrder_MarksOrderPaidAndUpdatesPaymentMethod()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());

        var order = NewOrder(tenant, "Marcos", 75m, "Pix");
        db.CustomerOrders.Add(order);
        await db.SaveChangesAsync();

        var handler = new PayCashOrderCommandHandler(db);
        var result = await handler.Handle(new PayCashOrderCommand(order.Id, "credit_card", 75m), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Paid", result.Value.PaymentStatus);
        Assert.Equal("credit_card", result.Value.PaymentMethod);
        Assert.Equal("Cartão Crédito", result.Value.PaymentLabel);
        Assert.Equal(75m, result.Value.PaidAmount);

        var updated = await db.CustomerOrders.FindAsync(order.Id);
        Assert.NotNull(updated);
        Assert.Equal("Paid", updated.PaymentStatus);
        Assert.Equal("credit_card", updated.PaymentMethod);
    }

    [Fact]
    public async Task ChangePaymentMethod_UpdatesMethodAndLabel()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());

        var order = NewOrder(tenant, "Lucas", 40m, "Pix");
        order.MarkAsPaid("pix", 40m);
        db.CustomerOrders.Add(order);
        await db.SaveChangesAsync();

        var handler = new ChangeCashOrderPaymentMethodCommandHandler(db);
        var result = await handler.Handle(new ChangeCashOrderPaymentMethodCommand(order.Id, "money"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("money", result.Value.PaymentMethod);
        Assert.Equal("Dinheiro", result.Value.PaymentLabel);

        var updated = await db.CustomerOrders.FindAsync(order.Id);
        Assert.NotNull(updated);
        Assert.Equal("money", updated.PaymentMethod);
    }

    [Fact]
    public async Task AdjustValue_UpdatesTotalAndRecordsReasonInNotes()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());

        var order = NewOrder(tenant, "Renata", 100m, "Pix");
        db.CustomerOrders.Add(order);
        await db.SaveChangesAsync();

        var handler = new AdjustCashOrderValueCommandHandler(db);
        var result = await handler.Handle(new AdjustCashOrderValueCommand(order.Id, 90m, "Desconto de fidelidade"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(90m, result.Value.Total);
        Assert.Contains("Desconto de fidelidade", result.Value.Notes);

        // Validation: negative amount or empty reason
        var negResult = await handler.Handle(new AdjustCashOrderValueCommand(order.Id, -10m, "Motivo"), CancellationToken.None);
        Assert.True(negResult.IsFailure);

        var emptyReason = await handler.Handle(new AdjustCashOrderValueCommand(order.Id, 80m, ""), CancellationToken.None);
        Assert.True(emptyReason.IsFailure);
    }

    [Fact]
    public async Task MarkAllPaid_SettlesAllPendingOrdersOfTheShift()
    {
        var tenant = Guid.NewGuid();
        using var db = DbFor(tenant, Guid.NewGuid().ToString());

        var o1 = NewOrder(tenant, "Pedido 1", 30m, "Pix");
        var o2 = NewOrder(tenant, "Pedido 2", 40m, "Dinheiro");
        var o3 = NewOrder(tenant, "Pedido 3", 50m, "Pix");
        o3.MarkAsPaid("pix", 50m); // Already paid

        db.CustomerOrders.AddRange(o1, o2, o3);
        await db.SaveChangesAsync();

        var handler = new MarkAllCashOrdersPaidCommandHandler(db);
        var result = await handler.Handle(new MarkAllCashOrdersPaidCommand(null, "money"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.PaidOrdersCount);
        Assert.Equal(0, result.Value.Report.PendingOrders.Count);
        Assert.Equal(3, result.Value.Report.PaidOrders.Count);
        Assert.Equal(120m, result.Value.Report.Summary.TotalGeral);
    }
}
