using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Queries.GetMissingPhotoProducts;

public record MissingPhotoProductDto(Guid Id, string Name, string Sku, Guid? CategoryId, string Category, bool IsActive);

public record GetMissingPhotoProductsQuery : IRequest<OperationResult<IReadOnlyList<MissingPhotoProductDto>>>;

public class GetMissingPhotoProductsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetMissingPhotoProductsQuery, OperationResult<IReadOnlyList<MissingPhotoProductDto>>>
{
    public async Task<OperationResult<IReadOnlyList<MissingPhotoProductDto>>> Handle(
        GetMissingPhotoProductsQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<MissingPhotoProductDto> items = await db.Products.AsNoTracking()
            .Where(p => p.ImageUrl == null || p.ImageUrl == "")
            .OrderBy(p => p.Category).ThenBy(p => p.Name)
            .Select(p => new MissingPhotoProductDto(p.Id, p.Name, p.Sku, p.CategoryId, p.Category, p.IsActive))
            .ToListAsync(cancellationToken);
        return OperationResult<IReadOnlyList<MissingPhotoProductDto>>.Success(items);
    }
}
