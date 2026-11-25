using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Categories;

internal static class CategoryLinker
{
    public static async Task LinkByNameAsync(IApplicationDbContext db, Product product, CancellationToken cancellationToken)
    {
        var name = product.Category.Trim();
        var lowered = name.ToLower();
        var category = await db.ProductCategories.FirstOrDefaultAsync(c => c.Name.ToLower() == lowered, cancellationToken);
        if (category is null)
        {
            var max = await db.ProductCategories.MaxAsync(c => (int?)c.DisplayOrder, cancellationToken);
            category = new ProductCategory(name, displayOrder: Math.Min((max ?? -1) + 1, ProductCategory.MaxDisplayOrder));
            db.ProductCategories.Add(category);
        }

        product.AssignCategory(category.Id, category.Name);
    }
}
