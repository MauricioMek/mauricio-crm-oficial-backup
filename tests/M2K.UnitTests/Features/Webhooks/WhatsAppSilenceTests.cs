using M2K.Application.Features.Webhooks.WhatsApp;

namespace M2K.UnitTests.Features.Webhooks;

public class WhatsAppSilenceTests
{
    [Fact]
    public void ListedNationalNumberMatchesTheWhatsAppJid()
    {
        Assert.True(WhatsAppIgnoredNumbers.Contains("6796054859", "556796054859"));
    }

    [Fact]
    public void FirstTurnGreetsAndLaterTurnsDoNotRepeatIt()
    {
        var first = WhatsAppAssistantPrompt.Build("Clínica Vida", "Não marque consulta.", true);
        var later = WhatsAppAssistantPrompt.Build("Clínica Vida", "Não marque consulta.", false);
        Assert.Contains("primeira mensagem", first);
        Assert.Contains("Não marque consulta.", first);
        Assert.Contains("Não repita saudação", later);
        Assert.Contains("atendente digital da empresa \"Clínica Vida\"", first);
    }

    [Fact]
    public void CatalogLinkUsesTheTenantSlugAndMustBeRepeatedLiterally()
    {
        var url = WhatsAppAssistantPrompt.CatalogUrl("clinica-vida-saude");
        var prompt = WhatsAppAssistantPrompt.Build("Clínica Vida", null, true, catalogUrl: url);
        Assert.Equal("/catalog.html?c=clinica-vida-saude", url);
        Assert.Contains("atendente digital da empresa \"Clínica Vida\"", prompt);
        Assert.Contains(url, prompt);
        Assert.Contains("envie este link de forma literal", prompt);
        Assert.Contains("Não feche pedidos por texto", prompt);
    }

    [Fact]
    public void ClosedWindowTellsTheAssistantToWelcomeAndCiteHours()
    {
        var prompt = WhatsAppAssistantPrompt.Build("Clínica Vida", null, true, withinServiceWindow: false, serviceHoursLabel: "1,2,3,4,5, 09:00 às 18:00");
        Assert.Contains("FECHADO", prompt);
        Assert.Contains("09:00 às 18:00", prompt);
        Assert.Contains("time humano responderá", prompt);
        Assert.Contains("Não prometa entrega imediata", prompt);
    }

    [Fact]
    public void ClosedSundayStaysShutAndEstimatesAreQuotedOnlyWhenAsked()
    {
        var sunday = new DateTime(2026, 10, 25, 15, 0, 0, DateTimeKind.Utc);
        Assert.False(WhatsAppServiceWindow.IsOpen("1,2,3,4,5", "09:00", "18:00", sunday));
        Assert.True(WhatsAppServiceWindow.IsOpen(null, null, null, sunday));
        var prompt = WhatsAppAssistantPrompt.Build("Clínica", null, true, 20, 40);
        Assert.Contains("somente se o cliente perguntar", prompt);
        Assert.Contains("retirada: 20 minutos", prompt);
    }

    [Fact]
    public void FifthAutomaticReplyTripsTheFuse()
    {
        Assert.False(WhatsAppServiceWindow.FuseTripped(4));
        Assert.True(WhatsAppServiceWindow.FuseTripped(5));
    }

    [Fact]
    public void FreightUsesCeilingKilometersMinusFranchise()
    {
        Assert.Equal(9m, WhatsAppFreight.Amount(3.2m, 5m, 2m, 2m));
        Assert.Equal("01310100", WhatsAppFreight.FindZip("meu cep é 01310-100"));
        Assert.True(WhatsAppFreight.AsksFreight("qual o frete?"));
        Assert.Null(WhatsAppFreight.FindZip("qual o frete?"));
    }

    [Fact]
    public void TurningAiOffSilencesEveryNumber()
    {
        Assert.True(WhatsAppIgnoredNumbers.ShouldSilence(false, null, "5511999998888"));
        Assert.False(WhatsAppIgnoredNumbers.ShouldSilence(true, null, "5511999998888"));
    }
}
