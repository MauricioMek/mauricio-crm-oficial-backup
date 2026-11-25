using M2K.Application.Features.Activities.Commands.CreateActivity;
using M2K.Application.Features.Activities.Queries.GetActivitiesTimeline;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/activities")]
[Authorize]
public sealed class ActivitiesController(ISender mediator) : ControllerBase
{
    [HttpPost]
    [RequirePermission(CrmPermissions.Activities.Create)]
    public async Task<IActionResult> Create(
        [FromBody] CreateActivityCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new
            {
                error = result.Error!.Code,
                message = result.Error.Message
            });
        }

        return Ok(new { id = result.Value, message = "Activity created successfully." });
    }

    [HttpGet]
    [RequirePermission(CrmPermissions.Activities.Read)]
    public async Task<IActionResult> GetTimeline(
        [FromQuery] GetActivitiesTimelineQuery query,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(query, cancellationToken);
        return Ok(result.Value);
    }
}
