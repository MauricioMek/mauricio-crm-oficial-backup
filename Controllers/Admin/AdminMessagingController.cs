using M2K.Application.Features.Messaging;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Admin;

/// <summary>SuperAdmin: WhatsApp channel, Meta price policy and monthly consumption of each tenant.</summary>
[ApiController]
[Authorize(Policy = "PlatformAdmin")]
public sealed class AdminMessagingController(ISender mediator) : ControllerBase
{
    public sealed record MessagingPolicyRequest(string? Channel, string? MetaPhoneNumberId, int Tier1Limit, decimal Tier1Rate, decimal Tier2Rate, bool? AllowOverquota = null);

    [HttpGet("api/admin/tenants/{tenantId:guid}/messaging")]
    public async Task<IActionResult> Get(Guid tenantId, CancellationToken ct)
    {
        var result = await mediator.Send(new GetTenantMessagingQuery(tenantId), ct);
        return result.IsFailure ? Error(result.Error!) : Ok(result.Value);
    }

    [HttpPut("api/admin/tenants/{tenantId:guid}/messaging")]
    public async Task<IActionResult> Update(Guid tenantId, [FromBody] MessagingPolicyRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new UpdateTenantMessagingCommand(
            tenantId, request.Channel ?? string.Empty, request.MetaPhoneNumberId, request.Tier1Limit, request.Tier1Rate, request.Tier2Rate, request.AllowOverquota ?? true), ct);
        return result.IsFailure ? Error(result.Error!) : Ok(result.Value);
    }

    /// <summary>Month-end closing: every active tenant with messages, tier costs and the total to bill.</summary>
    [HttpGet("api/admin/messaging/billing-summary")]
    public async Task<IActionResult> BillingSummary([FromQuery] string? period, CancellationToken ct)
    {
        var result = await mediator.Send(new GetMessagingBillingSummaryQuery(period), ct);
        return result.IsFailure ? Error(result.Error!) : Ok(result.Value);
    }

    /// <summary>Live USD/BRL quote, fetched only when the admin presses the button.</summary>
    [HttpGet("api/admin/fx/usd-brl")]
    public async Task<IActionResult> UsdBrl(CancellationToken ct)
    {
        var result = await mediator.Send(new GetUsdBrlQuoteQuery(), ct);
        return result.IsFailure
            ? StatusCode(StatusCodes.Status502BadGateway, new { error = result.Error!.Code, message = result.Error.Message })
            : Ok(new { bid = result.Value!.Bid, ask = result.Value.Ask, quotedAt = result.Value.QuotedAt, source = result.Value.Source });
    }

    private ObjectResult Error(Foundation.Core.Models.OperationError error) =>
        StatusCode(error.Code.Equals("not_found", StringComparison.OrdinalIgnoreCase) ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest,
            new { error = error.Code, message = error.Message });
}
