using M2K.Application.Features.Attendance;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace M2K_n8n_Saas.Controllers;

[ApiController]
[Route("api/public/orders")]
[AllowAnonymous]
[EnableCors("public-forms")]
[EnableRateLimiting("public-forms")]
public sealed class PublicOrderStatusController(ISender mediator) : ControllerBase
{
    [HttpGet("{orderId:guid}/status")]
    public async Task<IActionResult> Status(Guid orderId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetOrderStatusQuery(orderId), cancellationToken);
        if (result.IsFailure)
            return NotFound(new { error = result.Error?.Code, message = result.Error?.Message });
        var status = result.Value!;
        return Ok(new { orderId = status.OrderId, title = status.Title, status = status.Status, timeline = status.Timeline });
    }
}
