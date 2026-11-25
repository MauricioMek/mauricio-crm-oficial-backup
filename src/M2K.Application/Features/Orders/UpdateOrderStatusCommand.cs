using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Orders;

/// <summary>Moves an order along the belt: received | preparing | ready | completed | cancelled.</summary>
public record UpdateOrderStatusCommand(Guid Id, string Status) : IRequest<OperationResult<OrderDto>>;

public class UpdateOrderStatusCommandHandler(IApplicationDbContext db, IAuditService auditService)
    : IRequestHandler<UpdateOrderStatusCommand, OperationResult<OrderDto>>
{
    public async Task<OperationResult<OrderDto>> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
    {
        if (!OrderStatusNames.TryParse(request.Status, out var target))
        {
            return OperationResult<OrderDto>.Failure(OperationError.Validation("Etapa inválida. Use received, preparing, ready, completed ou cancelled."));
        }

        var order = await db.CustomerOrders.FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);
        if (order is null)
        {
            return OperationResult<OrderDto>.Failure(OperationError.NotFound("Pedido não encontrado."));
        }

        var previous = order.Status;
        try
        {
            order.MoveTo(target, DateTimeOffset.UtcNow);
        }
        catch (DomainException ex)
        {
            return OperationResult<OrderDto>.Failure(OperationError.Validation(ex.Message));
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.order.status",
            resourceType: "CustomerOrder",
            resourceId: order.Id.ToString(),
            data: new Dictionary<string, object?> { ["from"] = previous.ToString(), ["to"] = order.Status.ToString() },
            cancellationToken: cancellationToken);

        return OperationResult<OrderDto>.Success(GetOrdersQueryHandler.ToDto(order));
    }
}
