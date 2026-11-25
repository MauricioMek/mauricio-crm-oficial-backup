using M2K.Application.Features.Reports.Queries.GetDashboardMetrics;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/dashboard")]
[Authorize]
public sealed class DashboardController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [HttpGet("metrics")]
    [RequirePermission(CrmPermissions.Reports.Read)]
    public async Task<IActionResult> GetMetrics(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetDashboardMetricsQuery(), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }
}
