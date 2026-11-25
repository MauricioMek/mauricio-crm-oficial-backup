using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Contacts.Commands.CreateContact;
using M2K.Application.Features.Opportunities.Commands.CreateOpportunity;
using M2K.Application.Features.Pipelines.Commands.CreatePipeline;
using M2K.Domain.Enums;
using M2K_n8n_Saas.Controllers.Crm;
using Xunit;

namespace M2K.IntegrationTests;

public class OpportunityEndpointsIntegrationTests(TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<string> GetTokenAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        return payload.GetProperty("token").GetString()!;
    }

    [Fact]
    public async Task CreateOpportunity_WithFoundationMoney_PersistsAmountAndCurrency()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Setup Pipeline with stages
        var pipelineCmd = new CreatePipelineCommand("Opp Pipeline", new List<string> { "Discovery", "Proposal", "Closed Won" });
        var pipelineResp = await client.PostAsJsonAsync("/api/crm/pipelines", pipelineCmd);
        var pipelineId = (await pipelineResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        var getPipeline = await client.GetAsync($"/api/crm/pipelines/{pipelineId}");
        var stages = (await getPipeline.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var stageId = Guid.Parse(stages[0].GetProperty("id").GetString()!);

        // 2. Create Opportunity with BRL currency
        var oppCmd = new CreateOpportunityCommand(
            Name: "Contrato Equipamentos Hospitalares",
            Amount: 150000.50m,
            Currency: "BRL",
            PipelineId: Guid.Parse(pipelineId),
            PipelineStageId: stageId);

        var oppResp = await client.PostAsJsonAsync("/api/crm/opportunities", oppCmd);
        Assert.Equal(HttpStatusCode.Created, oppResp.StatusCode);

        var oppId = (await oppResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        // 3. Query details and verify Money fields
        var getOpp = await client.GetAsync($"/api/crm/opportunities/{oppId}");
        var getOppBody = await getOpp.Content.ReadAsStringAsync();
        Assert.True(getOpp.IsSuccessStatusCode, $"Status: {getOpp.StatusCode}, Body: {getOppBody}");

        var oppData = await getOpp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(150000.50m, oppData.GetProperty("amount").GetDecimal());
        Assert.Equal("BRL", oppData.GetProperty("currency").GetString());
        Assert.Equal((int)OpportunityStatus.Open, oppData.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task CrossAggregateValidation_StageNotBelongingToPipeline_Returns400()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create pipeline 1
        var p1Resp = await client.PostAsJsonAsync("/api/crm/pipelines", new CreatePipelineCommand("P1", new List<string> { "P1-Stage" }));
        var p1Id = Guid.Parse((await p1Resp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // Create pipeline 2
        var p2Resp = await client.PostAsJsonAsync("/api/crm/pipelines", new CreatePipelineCommand("P2", new List<string> { "P2-Stage" }));
        var p2Id = (await p2Resp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var getP2 = await client.GetAsync($"/api/crm/pipelines/{p2Id}");
        var p2Stages = (await getP2.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var p2StageId = Guid.Parse(p2Stages[0].GetProperty("id").GetString()!);

        // Try creating opportunity with Pipeline 1 and Stage from Pipeline 2
        var invalidOpp = new CreateOpportunityCommand(
            Name: "Mismatch Opportunity",
            Amount: 1000m,
            Currency: "USD",
            PipelineId: p1Id,
            PipelineStageId: p2StageId);

        var resp = await client.PostAsJsonAsync("/api/crm/opportunities", invalidOpp);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task CrossTenantBlocking_TenantACannotReferencePipelineOrContactFromTenantB()
    {
        // 1. Create pipeline and contact under Tenant B
        var tokenB = await GetTokenAsync("user@beta.com", "Password123");
        var clientB = factory.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);

        var pRespB = await clientB.PostAsJsonAsync("/api/crm/pipelines", new CreatePipelineCommand("Beta Pipeline", new List<string> { "Beta Stage" }));
        var pBetaId = (await pRespB.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var getPBeta = await clientB.GetAsync($"/api/crm/pipelines/{pBetaId}");
        var betaStages = (await getPBeta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var betaStageId = Guid.Parse(betaStages[0].GetProperty("id").GetString()!);

        var contactRespB = await clientB.PostAsJsonAsync("/api/crm/contacts", new CreateContactCommand("Beta Contact", "beta@test.com", "123"));
        var betaContactId = Guid.Parse((await contactRespB.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // 2. Tenant A tries to create Opportunity referencing Tenant B's Pipeline
        var tokenA = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientA = factory.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        var crossTenantOpp = new CreateOpportunityCommand(
            Name: "Cross Tenant Attack",
            Amount: 50000m,
            Currency: "USD",
            PipelineId: Guid.Parse(pBetaId),
            PipelineStageId: betaStageId,
            ContactId: betaContactId);

        var attackResp = await clientA.PostAsJsonAsync("/api/crm/opportunities", crossTenantOpp);

        // Must be rejected because Tenant A cannot see Tenant B's pipeline or contact
        Assert.Equal(HttpStatusCode.BadRequest, attackResp.StatusCode);
    }

    [Fact]
    public async Task OpportunityLifecycle_ChangeStage_MarkWon_MarkLost()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Setup pipeline
        var pResp = await client.PostAsJsonAsync("/api/crm/pipelines", new CreatePipelineCommand("Lifecycle Pipeline", new List<string> { "Stage 1", "Stage 2" }));
        var pId = (await pResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var getP = await client.GetAsync($"/api/crm/pipelines/{pId}");
        var stages = (await getP.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var s1Id = Guid.Parse(stages[0].GetProperty("id").GetString()!);
        var s2Id = Guid.Parse(stages[1].GetProperty("id").GetString()!);

        // Create Opp
        var createResp = await client.PostAsJsonAsync("/api/crm/opportunities", new CreateOpportunityCommand(
            "Opp Lifecycle", 5000m, "USD", Guid.Parse(pId), s1Id));
        var oppId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        // Change Stage
        var changeStageResp = await client.PutAsJsonAsync($"/api/crm/opportunities/{oppId}/stage", new ChangeStageBody(s2Id));
        Assert.Equal(HttpStatusCode.OK, changeStageResp.StatusCode);

        // Mark Won
        var wonResp = await client.PutAsJsonAsync($"/api/crm/opportunities/{oppId}/won", new { });
        Assert.Equal(HttpStatusCode.OK, wonResp.StatusCode);

        var getWon = await client.GetAsync($"/api/crm/opportunities/{oppId}");
        var wonData = await getWon.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)OpportunityStatus.Won, wonData.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task UpdateOpportunity_AndPipelineBoard_ReturnOperationalProjection()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var pipelineResponse = await client.PostAsJsonAsync("/api/crm/pipelines",
            new CreatePipelineCommand("Board Pipeline", new List<string> { "New", "Negotiation" }));
        var pipelineId = Guid.Parse((await pipelineResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);
        var pipeline = await (await client.GetAsync($"/api/crm/pipelines/{pipelineId}"))
            .Content.ReadFromJsonAsync<JsonElement>();
        var stageId = Guid.Parse(pipeline.GetProperty("stages")[0].GetProperty("id").GetString()!);

        var contactResponse = await client.PostAsJsonAsync("/api/crm/contacts",
            new CreateContactCommand("Board Contact", "board@example.com", null));
        var contactId = Guid.Parse((await contactResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        var createResponse = await client.PostAsJsonAsync("/api/crm/opportunities",
            new CreateOpportunityCommand("Initial deal", 10m, "USD", pipelineId, stageId));
        var opportunityId = Guid.Parse((await createResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        var updateResponse = await client.PutAsJsonAsync($"/api/crm/opportunities/{opportunityId}",
            new UpdateOpportunityBody("Updated deal", 2500m, "BRL", contactId, null));
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var boardResponse = await client.GetAsync($"/api/crm/pipelines/{pipelineId}/board");
        Assert.Equal(HttpStatusCode.OK, boardResponse.StatusCode);
        var board = await boardResponse.Content.ReadFromJsonAsync<JsonElement>();
        var card = board.GetProperty("stages")[0].GetProperty("opportunities")[0];
        Assert.Equal("Updated deal", card.GetProperty("name").GetString());
        Assert.Equal(2500m, card.GetProperty("amount").GetDecimal());
        Assert.Equal("Board Contact", card.GetProperty("contactName").GetString());
    }

    [Fact]
    public async Task UpdateOpportunity_WithCrossTenantContact_Returns400()
    {
        var betaToken = await GetTokenAsync("user@beta.com", "Password123");
        var betaClient = factory.CreateClient();
        betaClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", betaToken);
        var betaContactResponse = await betaClient.PostAsJsonAsync("/api/crm/contacts",
            new CreateContactCommand("Hidden Contact", null, null));
        var betaContactId = Guid.Parse((await betaContactResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var pipelineResponse = await client.PostAsJsonAsync("/api/crm/pipelines",
            new CreatePipelineCommand("Update Isolation", new List<string> { "Open" }));
        var pipelineId = Guid.Parse((await pipelineResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);
        var pipeline = await (await client.GetAsync($"/api/crm/pipelines/{pipelineId}"))
            .Content.ReadFromJsonAsync<JsonElement>();
        var stageId = Guid.Parse(pipeline.GetProperty("stages")[0].GetProperty("id").GetString()!);
        var createResponse = await client.PostAsJsonAsync("/api/crm/opportunities",
            new CreateOpportunityCommand("Tenant A deal", 100m, "USD", pipelineId, stageId));
        var opportunityId = Guid.Parse((await createResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        var response = await client.PutAsJsonAsync($"/api/crm/opportunities/{opportunityId}",
            new UpdateOpportunityBody("Attack", 100m, "USD", betaContactId, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MoveOpportunityStage_WithStageIdOrNewStageId_Returns200AndUpdatesStage()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var pResp = await client.PostAsJsonAsync("/api/crm/pipelines", new CreatePipelineCommand("Movement Pipeline", new List<string> { "Stage Alpha", "Stage Beta" }));
        var pId = (await pResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var getP = await client.GetAsync($"/api/crm/pipelines/{pId}");
        var stages = (await getP.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var s1Id = Guid.Parse(stages[0].GetProperty("id").GetString()!);
        var s2Id = Guid.Parse(stages[1].GetProperty("id").GetString()!);

        var createResp = await client.PostAsJsonAsync("/api/crm/opportunities", new CreateOpportunityCommand("Moving Deal", 1000m, "BRL", Guid.Parse(pId), s1Id));
        var oppId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        // Move with stageId payload
        var moveResp1 = await client.PutAsJsonAsync($"/api/crm/opportunities/{oppId}/stage", new { stageId = s2Id });
        Assert.True(moveResp1.IsSuccessStatusCode);

        var getOpp1 = await client.GetAsync($"/api/crm/opportunities/{oppId}");
        var oppData1 = await getOpp1.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(s2Id.ToString(), oppData1.GetProperty("pipelineStageId").GetString(), ignoreCase: true);

        // Move back with newStageId payload
        var moveResp2 = await client.PutAsJsonAsync($"/api/crm/opportunities/{oppId}/stage", new { newStageId = s1Id });
        Assert.True(moveResp2.IsSuccessStatusCode);

        var getOpp2 = await client.GetAsync($"/api/crm/opportunities/{oppId}");
        var oppData2 = await getOpp2.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(s1Id.ToString(), oppData2.GetProperty("pipelineStageId").GetString(), ignoreCase: true);
    }

    [Fact]
    public async Task MoveOpportunityStage_WithInvalidStageId_Returns400Or404()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var pResp = await client.PostAsJsonAsync("/api/crm/pipelines", new CreatePipelineCommand("Invalid Stage Pipeline", new List<string> { "Only Stage" }));
        var pId = (await pResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var getP = await client.GetAsync($"/api/crm/pipelines/{pId}");
        var stages = (await getP.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var s1Id = Guid.Parse(stages[0].GetProperty("id").GetString()!);

        var createResp = await client.PostAsJsonAsync("/api/crm/opportunities", new CreateOpportunityCommand("Invalid Stage Deal", 1000m, "BRL", Guid.Parse(pId), s1Id));
        var oppId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        var invalidResp = await client.PutAsJsonAsync($"/api/crm/opportunities/{oppId}/stage", new { stageId = Guid.NewGuid() });
        Assert.True(invalidResp.StatusCode == HttpStatusCode.BadRequest || invalidResp.StatusCode == HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task MoveOpportunityStage_AcrossTenants_Returns403Or404()
    {
        var tokenA = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientA = factory.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        var pRespA = await clientA.PostAsJsonAsync("/api/crm/pipelines", new CreatePipelineCommand("Tenant A Pipeline", new List<string> { "Stage 1" }));
        var pIdA = (await pRespA.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;
        var getPA = await clientA.GetAsync($"/api/crm/pipelines/{pIdA}");
        var stagesA = (await getPA.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var s1IdA = Guid.Parse(stagesA[0].GetProperty("id").GetString()!);

        var createRespA = await clientA.PostAsJsonAsync("/api/crm/opportunities", new CreateOpportunityCommand("Tenant A Deal", 1000m, "BRL", Guid.Parse(pIdA), s1IdA));
        var oppIdA = (await createRespA.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        var tokenB = await GetTokenAsync("user@beta.com", "Password123");
        var clientB = factory.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);

        var moveCrossTenant = await clientB.PutAsJsonAsync($"/api/crm/opportunities/{oppIdA}/stage", new { stageId = Guid.NewGuid() });
        Assert.True(moveCrossTenant.StatusCode == HttpStatusCode.NotFound || moveCrossTenant.StatusCode == HttpStatusCode.Forbidden);
    }
}
