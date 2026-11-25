using M2K.Infrastructure.WhatsApp;

namespace M2K.UnitTests.Infrastructure;

public class EvolutionPayloadTests
{
    [Fact]
    public void ReadsOpenStateAndNestedQr()
    {
        const string json = """
            {"instance":{"state":"open","ownerJid":"5511988887777@s.whatsapp.net"},"qrcode":{"base64":"abc","pairingCode":"1234-5678"}}
            """;
        var parsed = EvolutionPayload.Read(json);
        Assert.True(parsed.Connected);
        Assert.Equal("5511988887777", parsed.Phone);
        Assert.Equal("data:image/png;base64,abc", parsed.Qr);
        Assert.Equal("1234-5678", parsed.Pairing);
    }

    [Fact]
    public void KeepsAnExistingDataUrl()
    {
        Assert.Equal("data:image/png;base64,abc", EvolutionPayload.NormalizeQr("data:image/png;base64,abc"));
    }
}
