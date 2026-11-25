using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Categories.GetCategories;

public record GetCategoriesQuery : IRequest<OperationResult<IReadOnlyList<CategoryDto>>>;

public class GetCategoriesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCategoriesQuery, OperationResult<IReadOnlyList<CategoryDto>>>
{
    public async Task<OperationResult<IReadOnlyList<CategoryDto>>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
    {
        var categories = await db.ProductCategories.AsNoTracking()
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var counts = await db.Products.AsNoTracking()
            .Where(p => p.CategoryId != null)
            .GroupBy(p => p.CategoryId!.Value)
            .Select(g => new
            {
                CategoryId = g.Key,
                Total = g.Count(),
                Visible = g.Count(p => p.IsActive),
                MissingPhotos = g.Count(p => p.ImageUrl == null || p.ImageUrl == "")
            })
            .ToDictionaryAsync(x => x.CategoryId, cancellationToken);

        IReadOnlyList<CategoryDto> items = categories.Select(c =>
        {
            counts.TryGetValue(c.Id, out var n);
            return new CategoryDto(c.Id, c.Name, c.ImageUrl, c.DisplayOrder, c.IsActive,
                n?.Total ?? 0, n?.Visible ?? 0, n?.MissingPhotos ?? 0);
        }).ToList();

        return OperationResult<IReadOnlyList<CategoryDto>>.Success(items);
    }
}
