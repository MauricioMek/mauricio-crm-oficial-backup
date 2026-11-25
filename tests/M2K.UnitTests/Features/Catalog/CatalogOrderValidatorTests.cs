using M2K.Application.Features.Catalog.Public.SubmitCatalogOrder;
using Xunit;

namespace M2K.UnitTests.Features.Catalog;

public class CatalogOrderValidatorTests
{
    private static SubmitCatalogOrderCommand Order(string phone) => new(
        Guid.NewGuid(), "Maria Silva", phone,
        Items: [new CatalogOrderLine(Guid.NewGuid(), 1)]);

    [Theory]
    [InlineData("(11) 98888-7766")]
    [InlineData("1133334444")]
    [InlineData("+55 11 98888-7766")]
    public void Phone_WithDddAndNumber_IsAccepted(string phone)
    {
        var result = new SubmitCatalogOrderCommandValidator().Validate(Order(phone));

        Assert.True(result.IsValid, string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
    }

    [Theory]
    [InlineData("123")]
    [InlineData("abc")]
    [InlineData("(11) 9888")]
    [InlineData("999999999999999")]
    public void Phone_TooShortOrNotANumber_IsRejected(string phone)
    {
        var result = new SubmitCatalogOrderCommandValidator().Validate(Order(phone));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SubmitCatalogOrderCommand.CustomerPhone));
    }
}
