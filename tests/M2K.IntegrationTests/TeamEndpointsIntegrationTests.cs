using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Foundation.Access.Tenancy;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Teams.Commands.CreateTeam;
using M2K.Application.Features.Teams.DTOs;
using M2K_n8n_Saas.Controllers.Crm;
using Xunit;

namespace M2K.IntegrationTests;

public class TeamEndpointsIntegrationTests(TestWebApplicationFactory factory)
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
    public async Task Teams_FullLifecycle_InviteCreateAssign_WorksEndToEnd()
    {
        var token = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // 1. Get Collaborators
        var membersResp = await client.GetAsync("/api/crm/team/members");
        Assert.Equal(HttpStatusCode.OK, membersResp.StatusCode);
        var members = await membersResp.Content.ReadFromJsonAsync<List<CollaboratorDto>>();
        Assert.NotNull(members);
        Assert.True(members.Count >= 1);

        // 2. Create Team
        var teamName = "Growth Squad " + Guid.NewGuid().ToString("N")[..4];
        var createTeamCmd = new CreateTeamCommand(teamName, "Handles outbound and retention");
        var createResp = await client.PostAsJsonAsync("/api/crm/team/teams", createTeamCmd);
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);
        var teamId = Guid.Parse((await createResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()!);

        // 3. Invite New Collaborator
        var inviteEmail = $"nurse.{Guid.NewGuid():N}[..6]@clinica.com";
        var inviteBody = new InviteMemberDto(inviteEmail, "Nurse Beta", TenantAccessRole.Member, teamId);
        var inviteResp = await client.PostAsJsonAsync("/api/crm/team/invite", inviteBody);
        Assert.Equal(HttpStatusCode.OK, inviteResp.StatusCode);

        // 4. Verify Collaborators includes invited user
        var afterInviteResp = await client.GetAsync("/api/crm/team/members");
        var updatedMembers = await afterInviteResp.Content.ReadFromJsonAsync<List<CollaboratorDto>>();
        Assert.NotNull(updatedMembers);
        var invitedUser = updatedMembers.FirstOrDefault(u => u.Email == inviteEmail);
        Assert.NotNull(invitedUser);

        // 5. Query Teams and verify MemberCount is at least 1
        var teamsResp = await client.GetAsync("/api/crm/team/teams");
        Assert.Equal(HttpStatusCode.OK, teamsResp.StatusCode);
        var teams = await teamsResp.Content.ReadFromJsonAsync<List<TeamDto>>();
        Assert.NotNull(teams);
        var squad = teams.FirstOrDefault(t => t.Id == teamId);
        Assert.NotNull(squad);
        Assert.Equal(1, squad.MemberCount);

        // 6. Remove member from team
        var removeResp = await client.DeleteAsync($"/api/crm/team/teams/{teamId}/members/{invitedUser.AccountId}");
        Assert.Equal(HttpStatusCode.OK, removeResp.StatusCode);

        // 7. Delete Team
        var delTeamResp = await client.DeleteAsync($"/api/crm/team/teams/{teamId}");
        Assert.Equal(HttpStatusCode.OK, delTeamResp.StatusCode);
    }

    [Fact]
    public async Task Teams_TenantIsolation_Enforced()
    {
        var tokenAlpha = await GetTokenAsync("dr.alpha@clinica.com", "Password123");
        var clientAlpha = factory.CreateClient();
        clientAlpha.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenAlpha);

        var teamName = "Alpha Private Team " + Guid.NewGuid().ToString("N")[..4];
        var createTeamCmd = new CreateTeamCommand(teamName, "Private");
        var createResp = await clientAlpha.PostAsJsonAsync("/api/crm/team/teams", createTeamCmd);
        Assert.Equal(HttpStatusCode.OK, createResp.StatusCode);

        // Tenant Beta queries teams
        var tokenBeta = await GetTokenAsync("user@beta.com", "Password123");
        var clientBeta = factory.CreateClient();
        clientBeta.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenBeta);

        var getTeamsResp = await clientBeta.GetAsync("/api/crm/team/teams");
        Assert.Equal(HttpStatusCode.OK, getTeamsResp.StatusCode);
        var teams = await getTeamsResp.Content.ReadFromJsonAsync<List<TeamDto>>();
        Assert.NotNull(teams);
        Assert.DoesNotContain(teams, t => t.Name == teamName);
    }
}
