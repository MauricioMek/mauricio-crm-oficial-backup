using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Commands.RemoveOpportunityProduct;

public record RemoveOpportunityProductCommand(Guid OpportunityId, Guid ItemId) : IRequest<OperationResult>;

public class RemoveOpportunityProductCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<RemoveOpportunityProductCommand, OperationResult>
{
    public async Task<OperationResult> Handle(
        RemoveOpportunityProductCommand request,
        CancellationToken cancellationToken)
    {
        var item = await db.OpportunityProductItems
            .FirstOrDefaultAsync(i => i.Id == request.ItemId && i.OpportunityId == request.OpportunityId, cancellationToken);

        if (item == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Opportunity item not found."));
        }

        db.OpportunityProductItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.opportunity.remove_product",
            resourceType: "OpportunityProductItem",
            resourceId: item.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["opportunityId"] = request.OpportunityId,
                ["itemId"] = item.Id
            },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
