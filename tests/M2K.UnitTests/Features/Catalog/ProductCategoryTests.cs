using M2K.Application.Features.Categories.GetCategories;
using M2K.Application.Features.Products.Commands.SetProductStatus;
using M2K.Application.Features.Products.Queries.GetMissingPhotoProducts;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using M2K.UnitTests.Common.TestBuilders;

namespace M2K.UnitTests.Features.Catalog;

public class ProductCategoryTests
{
    [Fact]
    public async Task ListCountsVisibilityAndMissingPhotos_AndStatusSwitchHidesTheItem()
    {
        var tenant = Guid.NewGuid();
        using var db = TestDbContextFactory.Create(new TestTenantContext().AsOwner(tenant));
        var category = new ProductCategory("Consultas");
        db.ProductCategories.Add(category);
        var withPhoto = new Product("Consulta", "SRV-1", "Consultas", ProductType.Service, 100);
        withPhoto.AssignCategory(category.Id, category.Name);
        withPhoto.UpdateShowcase("/uploads/a.jpg", null, 0, 30);
        var noPhoto = new Product("Retorno", "SRV-2", "Consultas", ProductType.Service, 80);
        noPhoto.AssignCategory(category.Id, category.Name);
        db.Products.AddRange(withPhoto, noPhoto);
        await db.SaveChangesAsync();

        var list = await new GetCategoriesQueryHandler(db).Handle(new GetCategoriesQuery(), CancellationToken.None);
        var row = Assert.Single(list.Value!);
        Assert.Equal(2, row.TotalProducts);
        Assert.Equal(2, row.VisibleProducts);
        Assert.Equal(1, row.MissingPhotosCount);

        var missing = await new GetMissingPhotoProductsQueryHandler(db).Handle(new GetMissingPhotoProductsQuery(), CancellationToken.None);
        Assert.Equal(noPhoto.Id, Assert.Single(missing.Value!).Id);

        await new SetProductStatusCommandHandler(db).Handle(new SetProductStatusCommand(withPhoto.Id, false), CancellationToken.None);
        var after = await new GetCategoriesQueryHandler(db).Handle(new GetCategoriesQuery(), CancellationToken.None);
        Assert.Equal(1, Assert.Single(after.Value!).VisibleProducts);
    }
}
