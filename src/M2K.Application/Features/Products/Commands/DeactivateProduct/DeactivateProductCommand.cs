using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Commands.DeactivateProduct;

public record DeactivateProductCommand(Guid Id) : IRequest<OperationResult>;

public class DeactivateProductCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<DeactivateProductCommand, OperationResult>
{
    public async Task<OperationResult> Handle(DeactivateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
        if (product == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Product not found."));
        }

        product.Deactivate();
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.product.deactivate",
            resourceType: "Product",
            resourceId: product.Id.ToString(),
            data: new Dictionary<string, object?> { ["isActive"] = false },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
