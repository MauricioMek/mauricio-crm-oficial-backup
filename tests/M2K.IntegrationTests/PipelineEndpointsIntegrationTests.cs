using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Opportunities.Commands.CreateOpportunity;
using M2K.Application.Features.Pipelines.Commands.CreatePipeline;
using M2K_n8n_Saas.Controllers.Crm;
using Xunit;

namespace M2K.IntegrationTests;

public class PipelineEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task CreatePipeline_WithInitialStages_Returns201AndStages()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var cmd = new CreatePipelineCommand(
            "Commercial Sales",
            new List<string> { "Lead", "Contacted", "Proposal", "Negotiation", "Won" });

        var resp = await client.PostAsJsonAsync("/api/crm/pipelines", cmd);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

        var payload = await resp.Content.ReadFromJsonAsync<JsonElement>();
        var pipelineId = payload.GetProperty("id").GetString()!;

        // Query pipeline
        var getResp = await client.GetAsync($"/api/crm/pipelines/{pipelineId}");
        Assert.Equal(HttpStatusCode.OK, getResp.StatusCode);

        var getPayload = await getResp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Commercial Sales", getPayload.GetProperty("name").GetString());
        var stages = getPayload.GetProperty("stages");
        Assert.Equal(5, stages.GetArrayLength());
    }

    [Fact]
    public async Task AddStage_RenameStage_ReorderStage_OperatesCorrectly()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Create pipeline with 2 stages (0, 1)
        var createCmd = new CreatePipelineCommand("Stage Testing Pipeline", new List<string> { "First", "Second" });
        var createResp = await client.PostAsJsonAsync("/api/crm/pipelines", createCmd);
        var pipelineId = (await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        // 2. Add stage at order 2
        var addResp = await client.PostAsJsonAsync($"/api/crm/pipelines/{pipelineId}/stages", new AddStageBody("Third", 2));
        var addRespBody = await addResp.Content.ReadAsStringAsync();
        Assert.True(addResp.IsSuccessStatusCode, $"Status: {addResp.StatusCode}, Body: {addRespBody}");

        // Fetch pipeline to get stage IDs
        var getResp = await client.GetAsync($"/api/crm/pipelines/{pipelineId}");
        var stagesArray = (await getResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        Assert.Equal(3, stagesArray.GetArrayLength());

        var stageId = stagesArray[2].GetProperty("id").GetString()!;

        // 3. Rename stage
        var renameResp = await client.PutAsJsonAsync(
            $"/api/crm/pipelines/{pipelineId}/stages/{stageId}/rename",
            new RenameStageBody("Renamed Third"));
        Assert.Equal(HttpStatusCode.OK, renameResp.StatusCode);

        // Verify
        var verifyResp = await client.GetAsync($"/api/crm/pipelines/{pipelineId}");
        var verifyStages = (await verifyResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        Assert.Equal("Renamed Third", verifyStages[2].GetProperty("name").GetString());

        // 4. Move into an occupied position and verify contiguous ordering
        var reorderResp = await client.PutAsJsonAsync(
            $"/api/crm/pipelines/{pipelineId}/stages/{stageId}/reorder",
            new ReorderStageBody(0));
        Assert.Equal(HttpStatusCode.OK, reorderResp.StatusCode);

        var reorderedResp = await client.GetAsync($"/api/crm/pipelines/{pipelineId}");
        var reorderedStages = (await reorderedResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        Assert.Equal("Renamed Third", reorderedStages[0].GetProperty("name").GetString());
        Assert.Equal(0, reorderedStages[0].GetProperty("orderIndex").GetInt32());
        Assert.Equal(1, reorderedStages[1].GetProperty("orderIndex").GetInt32());
        Assert.Equal(2, reorderedStages[2].GetProperty("orderIndex").GetInt32());
    }

    [Fact]
    public async Task GetPipelineBoard_ReturnsStagesWithGroupedOpportunities()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var pipelineCmd = new CreatePipelineCommand("Grouped Board Pipeline", new List<string> { "Etapa 1", "Etapa 2", "Etapa 3" });
        var pipelineResp = await client.PostAsJsonAsync("/api/crm/pipelines", pipelineCmd);
        var pipelineId = (await pipelineResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        var getPipeline = await client.GetAsync($"/api/crm/pipelines/{pipelineId}");
        var stages = (await getPipeline.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("stages");
        var stage1Id = Guid.Parse(stages[0].GetProperty("id").GetString()!);
        var stage2Id = Guid.Parse(stages[1].GetProperty("id").GetString()!);

        // Create opportunities
        await client.PostAsJsonAsync("/api/crm/opportunities", new CreateOpportunityCommand("Opp Stage 1", 1000m, "BRL", Guid.Parse(pipelineId), stage1Id));
        await client.PostAsJsonAsync("/api/crm/opportunities", new CreateOpportunityCommand("Opp Stage 2", 2000m, "BRL", Guid.Parse(pipelineId), stage2Id));

        var boardResp = await client.GetAsync($"/api/crm/pipelines/{pipelineId}/board");
        Assert.Equal(HttpStatusCode.OK, boardResp.StatusCode);

        var boardPayload = await boardResp.Content.ReadFromJsonAsync<JsonElement>();
        var stagesArr = boardPayload.GetProperty("stages");
        Assert.Equal(3, stagesArr.GetArrayLength());

        var stage1Opps = stagesArr[0].GetProperty("opportunities");
        Assert.True(stage1Opps.GetArrayLength() >= 1);
        Assert.Equal("Opp Stage 1", stage1Opps[0].GetProperty("name").GetString());
        Assert.Equal(1000m, stage1Opps[0].GetProperty("amount").GetDecimal());
    }

    [Fact]
    public async Task GetPipelineBoard_WhenPipelineNotFound_Returns404()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var notFoundResp = await client.GetAsync($"/api/crm/pipelines/{Guid.NewGuid()}/board");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResp.StatusCode);
    }

    [Fact]
    public async Task GetPipelineBoard_IsIsolatedPerTenant()
    {
        var tokenB = await GetTokenAsync("user@beta.com", "Password123");
        var clientB = factory.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenB);

        var pipelineRespB = await clientB.PostAsJsonAsync("/api/crm/pipelines", new CreatePipelineCommand("Tenant B Pipeline", new List<string> { "Private Stage" }));
        var pipelineIdB = (await pipelineRespB.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!;

        var tokenA = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientA = factory.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenA);

        var boardRespA = await clientA.GetAsync($"/api/crm/pipelines/{pipelineIdB}/board");
        Assert.Equal(HttpStatusCode.NotFound, boardRespA.StatusCode);
    }
}
