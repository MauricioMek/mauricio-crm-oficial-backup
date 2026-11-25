using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Commands.SetProductStatus;

public record SetProductStatusCommand(Guid Id, bool IsActive) : IRequest<OperationResult>;

public class SetProductStatusCommandHandler(IApplicationDbContext db)
    : IRequestHandler<SetProductStatusCommand, OperationResult>
{
    public async Task<OperationResult> Handle(SetProductStatusCommand request, CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
        if (product is null)
            return OperationResult.Failure(OperationError.NotFound("Product not found."));

        if (request.IsActive) product.Activate();
        else product.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }
}
