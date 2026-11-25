using System.Globalization;
using M2K.Application.Features.Reports.Queries.GetDailySalesReport;
using M2K.Application.Features.Reports.Queries.GetMonthlySalesSummary;
using M2K.Application.Features.Reports.Queries.GetSalesReport;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/reports")]
[Authorize]
public sealed class ReportsController(ISender mediator) : ControllerBase
{
    [HttpGet]
    [HttpGet("sales")]
    [RequirePermission(CrmPermissions.Reports.Read)]
    public async Task<IActionResult> GetSalesReport(
        [FromQuery] string period = "last_30_days",
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetSalesReportQuery(period), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpGet("daily-sales")]
    [RequirePermission(CrmPermissions.Reports.Read)]
    public async Task<IActionResult> GetDailySalesReport(
        [FromQuery] string? date = null,
        CancellationToken cancellationToken = default)
    {
        DateOnly? parsedDate = null;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateOnly.TryParseExact(date.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            {
                return BadRequest(new { error = "invalid_date", message = "Formato de data inválido. Use YYYY-MM-DD." });
            }
            parsedDate = d;
        }

        var result = await mediator.Send(new GetDailySalesReportQuery(parsedDate), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }

    [HttpGet("monthly-summary")]
    [RequirePermission(CrmPermissions.Reports.Read)]
    public async Task<IActionResult> GetMonthlySummary(
        [FromQuery] int? year = null,
        [FromQuery] int? month = null,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetMonthlySalesSummaryQuery(year, month), cancellationToken);
        if (result.IsFailure)
        {
            return BadRequest(new { error = result.Error!.Code, message = result.Error.Message });
        }

        return Ok(result.Value);
    }
}
