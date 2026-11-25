using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Cash;

public record PayCashOrderCommand(
    Guid OrderId,
    string PaymentMethod,
    decimal? PaidAmount = null) : IRequest<OperationResult<CashOrderDto>>;

public class PayCashOrderCommandHandler(IApplicationDbContext db)
    : IRequestHandler<PayCashOrderCommand, OperationResult<CashOrderDto>>
{
    public async Task<OperationResult<CashOrderDto>> Handle(PayCashOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await db.CustomerOrders
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

        if (order is null)
        {
            return OperationResult<CashOrderDto>.Failure(
                OperationError.NotFound("Pedido não encontrado no caixa."));
        }

        order.MarkAsPaid(request.PaymentMethod, request.PaidAmount, DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);

        return OperationResult<CashOrderDto>.Success(CashMappingExtensions.ToDto(order));
    }
}
