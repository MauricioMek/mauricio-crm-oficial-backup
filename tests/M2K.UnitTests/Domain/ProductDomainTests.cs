using M2K.Domain.Entities;
using M2K.Domain.Enums;
using Xunit;

namespace M2K.UnitTests.Domain;

public class ProductDomainTests
{
    [Fact]
    public void Product_Creation_SetsDefaultsAndMoney()
    {
        var product = new Product(
            "Software License",
            "LIC-001",
            "Software",
            ProductType.Subscription,
            1500m,
            "BRL",
            "monthly",
            "Monthly SaaS license");

        Assert.Equal("Software License", product.Name);
        Assert.Equal("LIC-001", product.Sku);
        Assert.Equal(ProductType.Subscription, product.Type);
        Assert.Equal(1500m, product.Price.Amount);
        Assert.Equal("BRL", product.Price.Currency);
        Assert.True(product.IsActive);
    }

    [Fact]
    public void Product_ActivationDeactivation_Works()
    {
        var product = new Product("Setup", "SRV-01", "Services", ProductType.Service, 500m);
        Assert.True(product.IsActive);

        product.Deactivate();
        Assert.False(product.IsActive);

        product.Activate();
        Assert.True(product.IsActive);
    }

    [Fact]
    public void OpportunityProductItem_CalculatesTotal()
    {
        var oppId = Guid.NewGuid();
        var prodId = Guid.NewGuid();
        var item = new OpportunityProductItem(oppId, prodId, 3m, 250m, "BRL", "3 users license");

        Assert.Equal(oppId, item.OpportunityId);
        Assert.Equal(prodId, item.ProductId);
        Assert.Equal(3m, item.Quantity);
        Assert.Equal(250m, item.UnitPrice);
        Assert.Equal(750m, item.TotalAmount);
        Assert.Equal(750m, item.TotalPrice.Amount);
        Assert.Equal("BRL", item.TotalPrice.Currency);
    }
}
