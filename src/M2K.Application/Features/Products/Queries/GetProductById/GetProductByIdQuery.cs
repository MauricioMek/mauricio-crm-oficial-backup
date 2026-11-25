using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Products.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Queries.GetProductById;

public record GetProductByIdQuery(Guid Id) : IRequest<OperationResult<ProductDetailDto>>;

public class GetProductByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetProductByIdQuery, OperationResult<ProductDetailDto>>
{
    public async Task<OperationResult<ProductDetailDto>> Handle(
        GetProductByIdQuery request,
        CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
        if (product == null)
        {
            return OperationResult<ProductDetailDto>.Failure(OperationError.NotFound("Product not found."));
        }

        var dto = new ProductDetailDto(
            product.Id,
            product.Name,
            product.Sku,
            product.Category,
            product.Type,
            product.UnitPrice,
            product.Currency,
            product.BillingCycle,
            product.Description,
            product.IsActive,
            product.CreatedAtUtc,
            product.CreatedBy,
            product.UpdatedAtUtc,
            product.UpdatedBy,
            product.ImageUrl,
            product.AccentLabel,
            product.DisplayOrder,
            product.EstimatedDurationMinutes,
            product.CategoryId,
            ServiceModalityMap.ToNames(product.ServiceModalities),
            product.PreparationNotes);

        return OperationResult<ProductDetailDto>.Success(dto);
    }
}
