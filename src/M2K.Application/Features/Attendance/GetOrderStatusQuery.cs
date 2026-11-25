using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Attendance;

public record OrderStatusDto(Guid OrderId, string Title, string Status, IReadOnlyList<string> Timeline);

public record GetOrderStatusQuery(Guid OrderId) : IRequest<OperationResult<OrderStatusDto>>;

public class GetOrderStatusQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetOrderStatusQuery, OperationResult<OrderStatusDto>>
{
    public async Task<OperationResult<OrderStatusDto>> Handle(GetOrderStatusQuery request, CancellationToken cancellationToken)
    {
        // Orders of the catalog live on the operational belt: Recebido -> Em preparo -> Pronto -> Concluído.
        var belt = await db.CustomerOrders.IgnoreQueryFilters().AsNoTracking()
            .Where(o => o.Id == request.OrderId)
            .Select(o => new { o.Id, o.ItemsText, o.Status })
            .FirstOrDefaultAsync(cancellationToken);
        if (belt is not null)
        {
            var label = belt.Status switch
            {
                OrderStatus.Preparing => "Em preparo",
                OrderStatus.Ready => "Pronto",
                OrderStatus.Completed => "Entregue / Concluído",
                OrderStatus.Cancelled => "Cancelado",
                _ => "Recebido"
            };
            var title = belt.ItemsText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "Pedido";
            IReadOnlyList<string> beltTimeline = ["Recebido", "Em preparo", "Pronto", "Entregue / Concluído"];
            return OperationResult<OrderStatusDto>.Success(new OrderStatusDto(belt.Id, title, label, beltTimeline));
        }

        var order = await db.Opportunities.IgnoreQueryFilters().AsNoTracking()
            .Where(o => o.Id == request.OrderId)
            .Select(o => new { o.Id, o.Name, o.Status })
            .FirstOrDefaultAsync(cancellationToken);
        if (order is null)
            return OperationResult<OrderStatusDto>.Failure(OperationError.NotFound("Pedido não encontrado."));

        var current = order.Status switch
        {
            OpportunityStatus.Won => "Concluído / Entregue",
            OpportunityStatus.Lost => "Encerrado",
            _ => "Recebido"
        };
        IReadOnlyList<string> timeline = ["Recebido", "Em preparo / Confirmado", "Concluído / Entregue"];
        return OperationResult<OrderStatusDto>.Success(new OrderStatusDto(order.Id, order.Name, current, timeline));
    }
}
