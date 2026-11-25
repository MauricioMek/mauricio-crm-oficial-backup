using M2K.Application.Features.Orders;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

/// <summary>The operational belt: orders and appointment requests that came from the public catalog.</summary>
[ApiController]
[Route("api/crm/orders")]
[Authorize]
public sealed class OrdersController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [RequirePermission(CrmPermissions.Opportunities.Read)]
    public async Task<IActionResult> List([FromQuery] string? search, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetOrdersQuery(search), cancellationToken);
        return Ok(result.Value);
    }

    [HttpPost("simulate-test")]
    [RequirePermission(CrmPermissions.Opportunities.Create)]
    public async Task<IActionResult> Simulate(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new SimulateTestOrderCommand(), cancellationToken);
        return result.IsFailure
            ? BadRequest(new { error = result.Error!.Code, message = result.Error.Message })
            : Ok(result.Value);
    }

    [HttpPatch("{id:guid}/status")]
    [RequirePermission(CrmPermissions.Opportunities.Update)]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetStatusBody body, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new UpdateOrderStatusCommand(id, body.Status), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error!.Code == "not_found"
                ? NotFound(new { error = result.Error.Code, message = result.Error.Message })
                : BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    public sealed record SetStatusBody(string Status);
}
