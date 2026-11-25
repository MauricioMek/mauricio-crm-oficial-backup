using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Orders;

public record SimulateTestOrderCommand : IRequest<OperationResult<OrderDto>>;

public class SimulateTestOrderCommandHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<SimulateTestOrderCommand, OperationResult<OrderDto>>
{
    public const string Marker = "[SIMULAÇÃO/TESTE]";

    public async Task<OperationResult<OrderDto>> Handle(SimulateTestOrderCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<OrderDto>.Failure(OperationError.NotFound("Nenhuma empresa ativa."));

        var tenant = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => new { t.WhatsappNumber })
            .FirstOrDefaultAsync(cancellationToken);
        if (tenant is null)
            return OperationResult<OrderDto>.Failure(OperationError.NotFound("Empresa não encontrada."));

        var products = await db.Products.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .Take(2)
            .Select(p => new { p.Name, p.UnitPrice, p.Currency })
            .ToListAsync(cancellationToken);

        string items;
        decimal total;
        string currency;
        int count;
        if (products.Count == 0)
        {
            items = "1x Item de teste — R$ 10,00";
            total = 10m;
            currency = "BRL";
            count = 1;
        }
        else
        {
            currency = products[0].Currency;
            items = string.Join('\n', products.Select(p => $"1x {p.Name} — {p.UnitPrice:0.00} {p.Currency}"));
            total = products.Sum(p => p.UnitPrice);
            count = products.Count;
        }

        var phone = string.IsNullOrWhiteSpace(tenant.WhatsappNumber) ? "(11) 99999-0000" : tenant.WhatsappNumber.Trim();
        var order = new CustomerOrder(
            tenantId, null, "Cliente Teste (Simulador)", phone, "pickup",
            total, currency, items, count, "Pedido gerado pelo simulador da esteira", "Teste",
            Marker, null, null);
        db.CustomerOrders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        return OperationResult<OrderDto>.Success(GetOrdersQueryHandler.ToDto(order));
    }
}
