using M2K.Application.Features.Ai.Commands.ExtractStructuredData;
using M2K.Application.Features.Ai.Commands.GenerateLeadSummary;
using M2K.Application.Features.Ai.Commands.GenerateReplySuggestion;
using M2K.Application.Features.Ai.Queries.GetAiHistory;
using M2K.Domain.Enums;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/ai")]
[Authorize]
[RequirePlanModule(PlanModule.Ai)]
public sealed class AiController(ISender mediator) : ControllerBase
{
    [HttpPost("summarize-lead/{leadId:guid}")]
    [RequirePermission(CrmPermissions.Ai.Execute)]
    public async Task<IActionResult> SummarizeLead(Guid leadId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GenerateLeadSummaryCommand(leadId), cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error!.Code == "not_found")
            {
                return NotFound(new { error = result.Error.Code, message = result.Error.Message });
            }

            return BadRequest(new { error = result.Error.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost("suggest-reply")]
    [RequirePermission(CrmPermissions.Ai.Execute)]
    public async Task<IActionResult> SuggestReply(
        [FromBody] GenerateReplySuggestionCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpPost("extract-data")]
    [RequirePermission(CrmPermissions.Ai.Execute)]
    public async Task<IActionResult> ExtractData(
        [FromBody] ExtractStructuredDataCommand command,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpGet("history")]
    [RequirePermission(CrmPermissions.Ai.Read)]
    public async Task<IActionResult> GetHistory(
        [FromQuery] Guid? leadId = null,
        [FromQuery] string? feature = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetAiHistoryQuery(leadId, feature, pageNumber, pageSize), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }
}
