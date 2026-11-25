using M2K.Application.Features.Forms.Public.GetPublicForm;
using M2K.Application.Features.Forms.Public.SubmitPublicForm;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace M2K_n8n_Saas.Controllers;

[ApiController]
[Route("api/public/forms")]
[AllowAnonymous]
[EnableCors("public-forms")]
[EnableRateLimiting("public-forms")]
public sealed class PublicFormsController(ISender mediator) : ControllerBase
{
    [HttpGet("{token}")]
    public async Task<IActionResult> GetPublicForm(
        string token,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetPublicFormQuery(token), cancellationToken);
        if (result.IsFailure)
        {
            return NotFound(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost("{token}/submit")]
    public async Task<IActionResult> Submit(
        string token,
        [FromBody] Dictionary<string, string> data,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new SubmitPublicFormCommand(token, data), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error?.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        }

        return Ok(result.Value);
    }
}
