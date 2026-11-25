using Foundation.Access.Tenancy;
using M2K.Application.Features.Teams.Commands.AddTeamMember;
using M2K.Application.Features.Teams.Commands.CreateTeam;
using M2K.Application.Features.Teams.Commands.DeleteTeam;
using M2K.Application.Features.Teams.Commands.InviteTenantUser;
using M2K.Application.Features.Teams.Commands.RemoveTeamMember;
using M2K.Application.Features.Teams.Commands.UpdateTeam;
using M2K.Application.Features.Teams.Queries.GetCollaborators;
using M2K.Application.Features.Teams.Queries.GetTeams;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/team")]
[Authorize]
public sealed class TeamController(ISender mediator) : ControllerBase
{
    [HttpGet("members")]
    [RequirePermission(CrmPermissions.Team.Read)]
    public async Task<IActionResult> GetMembers(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetCollaboratorsQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost("invite")]
    [RequirePermission(CrmPermissions.Team.Manage)]
    public async Task<IActionResult> InviteMember(
        [FromBody] InviteMemberDto body,
        CancellationToken cancellationToken)
    {
        var command = new InviteTenantUserCommand(body.Email, body.DisplayName, body.Role, body.TeamId);
        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Code == "conflict")
            {
                return Conflict(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { id = result.Value, message = "User invited successfully." });
    }

    [HttpGet("teams")]
    [RequirePermission(CrmPermissions.Team.Read)]
    public async Task<IActionResult> GetTeams(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetTeamsQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost("teams")]
    [RequirePermission(CrmPermissions.Team.Manage)]
    public async Task<IActionResult> CreateTeam(
        [FromBody] CreateTeamCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "conflict")
            {
                return Conflict(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { id = result.Value, message = "Team created successfully." });
    }

    [HttpPut("teams/{id:guid}")]
    [RequirePermission(CrmPermissions.Team.Manage)]
    public async Task<IActionResult> UpdateTeam(
        Guid id,
        [FromBody] UpdateTeamDto body,
        CancellationToken cancellationToken)
    {
        var command = new UpdateTeamCommand(id, body.Name, body.Description, body.LeaderId);
        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Team updated successfully." });
    }

    [HttpDelete("teams/{id:guid}")]
    [RequirePermission(CrmPermissions.Team.Manage)]
    public async Task<IActionResult> DeleteTeam(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteTeamCommand(id), cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Team deleted successfully." });
    }

    [HttpPost("teams/{id:guid}/members")]
    [RequirePermission(CrmPermissions.Team.Manage)]
    public async Task<IActionResult> AddMember(
        Guid id,
        [FromBody] AddMemberDto body,
        CancellationToken cancellationToken)
    {
        var command = new AddTeamMemberCommand(id, body.AccountId);
        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Member added to team successfully." });
    }

    [HttpDelete("teams/{id:guid}/members/{accountId:guid}")]
    [RequirePermission(CrmPermissions.Team.Manage)]
    public async Task<IActionResult> RemoveMember(
        Guid id,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var command = new RemoveTeamMemberCommand(id, accountId);
        var result = await mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(new { success = true, message = "Member removed from team successfully." });
    }
}

public record InviteMemberDto(
    string Email,
    string DisplayName,
    TenantAccessRole Role,
    Guid? TeamId = null);

public record UpdateTeamDto(
    string Name,
    string? Description = null,
    Guid? LeaderId = null);

public record AddMemberDto(Guid AccountId);
