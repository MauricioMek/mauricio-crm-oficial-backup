using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Cash;

public record ChangeCashOrderPaymentMethodCommand(
    Guid OrderId,
    string PaymentMethod) : IRequest<OperationResult<CashOrderDto>>;

public class ChangeCashOrderPaymentMethodCommandHandler(IApplicationDbContext db)
    : IRequestHandler<ChangeCashOrderPaymentMethodCommand, OperationResult<CashOrderDto>>
{
    public async Task<OperationResult<CashOrderDto>> Handle(ChangeCashOrderPaymentMethodCommand request, CancellationToken cancellationToken)
    {
        var order = await db.CustomerOrders
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

        if (order is null)
        {
            return OperationResult<CashOrderDto>.Failure(
                OperationError.NotFound("Pedido não encontrado no caixa."));
        }

        order.ChangePaymentMethod(request.PaymentMethod);
        await db.SaveChangesAsync(cancellationToken);

        return OperationResult<CashOrderDto>.Success(CashMappingExtensions.ToDto(order));
    }
}
