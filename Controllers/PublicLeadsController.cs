using M2K.Application.Features.Leads.Public.CreatePublicLead;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace M2K_n8n_Saas.Controllers;

[ApiController]
[Route("api/public/leads")]
[AllowAnonymous]
[EnableCors("public-forms")]
[EnableRateLimiting("public-forms")]
public sealed class PublicLeadsController(ISender mediator) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreatePublicLeadCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(new
        {
            success = true,
            leadId = result.Value,
            message = "Lead registrado com sucesso."
        });
    }
}

