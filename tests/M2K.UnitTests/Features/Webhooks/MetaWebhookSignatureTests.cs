using M2K.Application.Features.Webhooks.WhatsApp;
using Xunit;

namespace M2K.UnitTests.Features.Webhooks;

public class MetaWebhookSignatureTests
{
    private const string AppSecret = "test_meta_app_secret_4782a057279cc12bb8111549";
    private const string RawBody = """{"object":"whatsapp_business_account","entry":[]}""";

    [Fact]
    public void Compute_GeneratesSha256PrefixedLowercaseHex()
    {
        var signature = MetaWebhookSignature.Compute(AppSecret, RawBody);

        Assert.NotNull(signature);
        Assert.StartsWith("sha256=", signature);
        Assert.Equal(71, signature.Length); // "sha256=" (7) + 64 hex characters (32 bytes)
        Assert.Equal(signature.ToLowerInvariant(), signature);
    }

    [Fact]
    public void IsValid_AcceptsValidSignature()
    {
        var signature = MetaWebhookSignature.Compute(AppSecret, RawBody);

        var valid = MetaWebhookSignature.IsValid(AppSecret, RawBody, signature);

        Assert.True(valid);
    }

    [Fact]
    public void IsValid_RejectsDifferentSecret()
    {
        var signature = MetaWebhookSignature.Compute(AppSecret, RawBody);

        var valid = MetaWebhookSignature.IsValid("wrong_secret_12345", RawBody, signature);

        Assert.False(valid);
    }

    [Fact]
    public void IsValid_RejectsTamperedBody()
    {
        var signature = MetaWebhookSignature.Compute(AppSecret, RawBody);
        var tamperedBody = RawBody + " ";

        var valid = MetaWebhookSignature.IsValid(AppSecret, tamperedBody, signature);

        Assert.False(valid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("invalid_signature_without_prefix")]
    [InlineData("sha256=")]
    [InlineData("sha256=not_a_valid_hex_string_zzz!")]
    [InlineData("md5=abcdef1234567890")]
    public void IsValid_RejectsMalformedSignatures(string? invalidHeader)
    {
        var valid = MetaWebhookSignature.IsValid(AppSecret, RawBody, invalidHeader);

        Assert.False(valid);
    }
}
