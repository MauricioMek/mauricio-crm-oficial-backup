using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Cash;

public record AdjustCashOrderValueCommand(
    Guid OrderId,
    decimal NewTotal,
    string Reason) : IRequest<OperationResult<CashOrderDto>>;

public class AdjustCashOrderValueCommandHandler(IApplicationDbContext db)
    : IRequestHandler<AdjustCashOrderValueCommand, OperationResult<CashOrderDto>>
{
    public async Task<OperationResult<CashOrderDto>> Handle(AdjustCashOrderValueCommand request, CancellationToken cancellationToken)
    {
        if (request.NewTotal < 0)
        {
            return OperationResult<CashOrderDto>.Failure(
                OperationError.Validation("O novo valor não pode ser negativo."));
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return OperationResult<CashOrderDto>.Failure(
                OperationError.Validation("O motivo do ajuste é obrigatório."));
        }

        var order = await db.CustomerOrders
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

        if (order is null)
        {
            return OperationResult<CashOrderDto>.Failure(
                OperationError.NotFound("Pedido não encontrado no caixa."));
        }

        try
        {
            order.AdjustValue(request.NewTotal, request.Reason, DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            return OperationResult<CashOrderDto>.Success(CashMappingExtensions.ToDto(order));
        }
        catch (Exception ex)
        {
            return OperationResult<CashOrderDto>.Failure(
                OperationError.Validation(ex.Message));
        }
    }
}
