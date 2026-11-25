using Foundation.Core.Models;
using Foundation.Core.Utilities;
using Foundation.Domain.Primitives;

namespace M2K.UnitTests.Domain;

public class FoundationPrimitivesTests
{
    [Fact]
    public void Money_SupportsAdditionAndEnforcesSameCurrency()
    {
        var m1 = new Money(150.50m, "BRL");
        var m2 = new Money(49.50m, "BRL");

        var sum = m1.Add(m2);

        Assert.Equal(200.00m, sum.Amount);
        Assert.Equal("BRL", sum.Currency);

        var usd = new Money(10.00m, "USD");
        Assert.Throws<InvalidOperationException>(() => m1.Add(usd));
    }

    [Fact]
    public void DateRange_CalculatesInclusionCorrectly()
    {
        var start = new DateOnly(2026, 1, 1);
        var end = new DateOnly(2026, 1, 31);
        var range = new DateRange(start, end);

        Assert.True(range.Contains(new DateOnly(2026, 1, 15)));
        Assert.True(range.Contains(new DateOnly(2026, 1, 1)));
        Assert.True(range.Contains(new DateOnly(2026, 1, 31)));
        Assert.False(range.Contains(new DateOnly(2026, 2, 1)));
    }

    [Fact]
    public void OperationResult_RepresentsSuccessAndFailureProperly()
    {
        var success = OperationResult<string>.Success("All good");
        Assert.True(success.IsSuccess);
        Assert.Equal("All good", success.Value);
        Assert.Null(success.Error);

        var failure = OperationResult<string>.Failure(new OperationError("INVALID_INPUT", "Invalid data"));
        Assert.False(failure.IsSuccess);
        Assert.Null(failure.Value);
        Assert.NotNull(failure.Error);
        Assert.Equal("INVALID_INPUT", failure.Error!.Code);
    }

    [Fact]
    public void SecureCodeGenerator_GeneratesNumericAndAlphanumericCodes()
    {
        var numeric = SecureCodeGenerator.GenerateDigits(6);
        Assert.Equal(6, numeric.Length);
        Assert.True(numeric.All(char.IsDigit));

        var token = SecureCodeGenerator.GenerateAlphaNumeric(32);
        Assert.Equal(32, token.Length);
    }
}
