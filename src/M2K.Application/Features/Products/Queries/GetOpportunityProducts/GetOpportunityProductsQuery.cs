using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Products.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Queries.GetOpportunityProducts;

public record GetOpportunityProductsQuery(Guid OpportunityId) : IRequest<OperationResult<IReadOnlyList<OpportunityProductItemDto>>>;

public class GetOpportunityProductsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetOpportunityProductsQuery, OperationResult<IReadOnlyList<OpportunityProductItemDto>>>
{
    public async Task<OperationResult<IReadOnlyList<OpportunityProductItemDto>>> Handle(
        GetOpportunityProductsQuery request,
        CancellationToken cancellationToken)
    {
        var oppExists = await db.Opportunities.AnyAsync(o => o.Id == request.OpportunityId, cancellationToken);
        if (!oppExists)
        {
            return OperationResult<IReadOnlyList<OpportunityProductItemDto>>.Failure(OperationError.NotFound("Opportunity not found."));
        }

        var query = from item in db.OpportunityProductItems.AsNoTracking()
                    join prod in db.Products.AsNoTracking() on item.ProductId equals prod.Id
                    where item.OpportunityId == request.OpportunityId
                    select new OpportunityProductItemDto(
                        item.Id,
                        item.OpportunityId,
                        item.ProductId,
                        prod.Name,
                        prod.Sku,
                        item.Quantity,
                        item.UnitPrice,
                        item.Currency,
                        item.Quantity * item.UnitPrice,
                        item.Notes,
                        item.CreatedAtUtc);

        var list = await query.ToListAsync(cancellationToken);
        return OperationResult<IReadOnlyList<OpportunityProductItemDto>>.Success(list);
    }
}
