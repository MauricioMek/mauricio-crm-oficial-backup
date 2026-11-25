using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Commands.AddOpportunityProduct;

public record AddOpportunityProductCommand(
    Guid OpportunityId,
    Guid ProductId,
    decimal Quantity,
    decimal? UnitPrice = null,
    string? Notes = null) : IRequest<OperationResult<Guid>>;

public class AddOpportunityProductCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<AddOpportunityProductCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(
        AddOpportunityProductCommand request,
        CancellationToken cancellationToken)
    {
        var opp = await db.Opportunities.FirstOrDefaultAsync(o => o.Id == request.OpportunityId, cancellationToken);
        if (opp == null)
        {
            return OperationResult<Guid>.Failure(OperationError.NotFound("Opportunity not found in current tenant."));
        }

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.ProductId, cancellationToken);
        if (product == null)
        {
            return OperationResult<Guid>.Failure(OperationError.NotFound("Product not found in current tenant."));
        }

        var price = request.UnitPrice ?? product.UnitPrice;
        var item = new OpportunityProductItem(
            opp.Id,
            product.Id,
            request.Quantity,
            price,
            product.Currency,
            request.Notes);

        db.OpportunityProductItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.opportunity.add_product",
            resourceType: "OpportunityProductItem",
            resourceId: item.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["opportunityId"] = opp.Id,
                ["productId"] = product.Id,
                ["quantity"] = item.Quantity,
                ["unitPrice"] = item.UnitPrice,
                ["totalAmount"] = item.TotalAmount
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(item.Id);
    }
}
