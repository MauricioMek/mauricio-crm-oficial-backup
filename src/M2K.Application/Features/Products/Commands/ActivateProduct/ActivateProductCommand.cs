using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Commands.ActivateProduct;

public record ActivateProductCommand(Guid Id) : IRequest<OperationResult>;

public class ActivateProductCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<ActivateProductCommand, OperationResult>
{
    public async Task<OperationResult> Handle(ActivateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
        if (product == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Product not found."));
        }

        product.Activate();
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.product.activate",
            resourceType: "Product",
            resourceId: product.Id.ToString(),
            data: new Dictionary<string, object?> { ["isActive"] = true },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
