using M2K.Domain.Entities;
using M2K.Infrastructure.Ai;
using Xunit;

namespace M2K.UnitTests.Domain;

public class AiDomainTests
{
    [Fact]
    public void AiInteractionLog_Creation_SetsPropertiesCorrectly()
    {
        var leadId = Guid.NewGuid();
        var log = new AiInteractionLog(
            "lead_summary",
            "Summarize John Doe",
            "John Doe is a qualified prospect.",
            150,
            420,
            leadId: leadId);

        Assert.Equal("lead_summary", log.Feature);
        Assert.Equal("Summarize John Doe", log.Prompt);
        Assert.Equal("John Doe is a qualified prospect.", log.Response);
        Assert.Equal(150, log.TokensUsed);
        Assert.Equal(420, log.LatencyMs);
        Assert.Equal(leadId, log.LeadId);
        Assert.Null(log.ContactId);
    }

    [Fact]
    public async Task CrmAiService_SummarizeLead_GeneratesInsights()
    {
        var service = new CrmAiService();
        var lead = new Lead("Carlos Silva", "carlos@techcorp.com", "+5511999998888", "TechCorp");
        lead.Qualify();

        var activities = new List<Activity>
        {
            new Activity(M2K.Domain.Enums.ActivityType.Meeting, "Product demo call", "Notes from demo", DateTimeOffset.UtcNow, leadId: lead.Id),
            new Activity(M2K.Domain.Enums.ActivityType.Call, "Intro call", "Notes from intro", DateTimeOffset.UtcNow, leadId: lead.Id)
        };

        var result = await service.SummarizeLeadAsync(lead, activities);

        Assert.NotNull(result.Summary);
        Assert.Contains("Carlos Silva", result.Summary);
        Assert.Contains("TechCorp", result.Summary);
        Assert.NotEmpty(result.KeyInsights);
        Assert.NotNull(result.NextBestAction);
        Assert.True(result.TokensUsed > 0);
    }

    [Fact]
    public async Task CrmAiService_SuggestReply_UsesOneVoiceAndCompanyInstructions()
    {
        var service = new CrmAiService();

        var plain = await service.SuggestReplyAsync("Can you send more details?");
        Assert.Contains("não invento", plain.SuggestedReply);
        Assert.DoesNotContain("conversa rápida", plain.SuggestedReply);

        var guided = await service.SuggestReplyAsync("Quanto custa?", "Não marque consulta.");
        Assert.Contains("Não marque consulta.", guided.SuggestedReply);
    }

    [Fact]
    public async Task CrmAiService_ExtractData_IdentifiesEntities()
    {
        var service = new CrmAiService();
        var rawText = "Olá, meu nome: Mariana Costa\nempresa: Solar Tech\nemail: mariana@solar.io\ntelefone: +55 11 98888-7777\nGostaria de um orçamento para instalação.";

        var result = await service.ExtractDataAsync(rawText);

        Assert.Equal("Mariana Costa", result.Name);
        Assert.Equal("Solar Tech", result.Company);
        Assert.Equal("mariana@solar.io", result.Email);
        Assert.NotNull(result.Phone);
        Assert.Equal("pricing_request", result.Intent);
    }
}
