using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Webhooks.WhatsApp;
using MediatR;
using M2K.Domain.Security;
using M2K.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Controllers.Crm;

[ApiController]
[Route("api/crm/whatsapp")]
[Authorize]
public sealed class WhatsAppConnectionController(IWhatsAppConnectionService connections, ISender mediator) : ControllerBase
{
    public sealed record IgnoredNumbersRequest(string? Numbers);

    /// <summary>Numbers that never receive automatic AI replies (customers, staff, personal contacts).</summary>
    [HttpGet("ignored-numbers")]
    [RequirePermission(CrmPermissions.Communication.Read)]
    public async Task<IActionResult> GetIgnoredNumbers(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetWhatsAppIgnoredNumbersQuery(), cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error?.Code, message = result.Error?.Message }) : Ok(result.Value);
    }

    [HttpPut("ignored-numbers")]
    [RequirePermission(CrmPermissions.Communication.Write)]
    public async Task<IActionResult> SetIgnoredNumbers([FromBody] IgnoredNumbersRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new SetWhatsAppIgnoredNumbersCommand(request.Numbers), cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error?.Code, message = result.Error?.Message }) : Ok(result.Value);
    }

    public sealed record SendTextRequest(string? Phone, string? Text);

    /// <summary>This month's WhatsApp consumption of the active company (read-only for the merchant).</summary>
    [HttpGet("usage")]
    [RequirePermission(CrmPermissions.Communication.Read)]
    public async Task<IActionResult> Usage([FromServices] IConfiguration configuration, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new M2K.Application.Features.Messaging.GetWhatsAppUsageQuery(), cancellationToken);
        if (result.IsFailure) return BadRequest(new { error = result.Error?.Code, message = result.Error?.Message });
        var usage = result.Value!;
        return Ok(new
        {
            period = usage.Period,
            usedCount = usage.UsedCount,
            tier1Limit = usage.Tier1Limit,
            tier1Rate = usage.Tier1Rate,
            tier2Rate = usage.Tier2Rate,
            tier1Cost = usage.Tier1Cost,
            tier2Cost = usage.Tier2Cost,
            totalCost = usage.TotalCost,
            percentage = usage.Percentage,
            channel = usage.Channel,
            allowOverquota = usage.AllowOverquota,
            level = usage.Level,
            // Where "Solicitar aumento de franquia" goes: the platform owner's WhatsApp, digits only (empty until configured).
            ownerWhatsApp = new string((configuration["Platform:OwnerWhatsApp"] ?? string.Empty).Where(char.IsDigit).ToArray())
        });
    }

    /// <summary>Sends a text through the tenant's active channel (Meta Cloud API). QR-code tenants send through n8n.</summary>
    [HttpPost("send")]
    [RequirePermission(CrmPermissions.Communication.Write)]
    public async Task<IActionResult> SendText([FromBody] SendTextRequest request, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new M2K.Application.Features.Messaging.SendWhatsAppTextCommand(request.Phone ?? string.Empty, request.Text ?? string.Empty), cancellationToken);
        if (result.IsFailure)
        {
            var error = new { error = result.Error?.Code, message = result.Error?.Message };
            return result.Error?.Code == "quota_exceeded" ? StatusCode(StatusCodes.Status402PaymentRequired, error) : BadRequest(error);
        }
        return Ok(new { messageId = result.Value!.MessageId, mocked = result.Value.Mocked });
    }

    [HttpGet("assistant-profile")]
    [RequirePermission(CrmPermissions.Communication.Read)]
    public async Task<IActionResult> GetAssistantProfile(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetWhatsAppAssistantProfileQuery(), cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error?.Code, message = result.Error?.Message }) : Ok(result.Value);
    }

    [HttpPut("assistant-profile")]
    [RequirePermission(CrmPermissions.Communication.Write)]
    public async Task<IActionResult> SetAssistantProfile([FromBody] SetWhatsAppAssistantProfileCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error?.Code, message = result.Error?.Message }) : Ok(result.Value);
    }

    [HttpGet("assistant")]
    [RequirePermission(CrmPermissions.Communication.Read)]
    public async Task<IActionResult> GetAssistant(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetWhatsAppAiSettingsQuery(), cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error?.Code, message = result.Error?.Message }) : Ok(result.Value);
    }

    [HttpPut("assistant")]
    [RequirePermission(CrmPermissions.Communication.Write)]
    public async Task<IActionResult> SetAssistant([FromBody] SetWhatsAppAiEnabledCommand command, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(command, cancellationToken);
        return result.IsFailure ? BadRequest(new { error = result.Error?.Code, message = result.Error?.Message }) : Ok(result.Value);
    }

    [HttpGet("status")]
    [RequirePermission(CrmPermissions.Communication.Read)]
    public async Task<IActionResult> Status(CancellationToken cancellationToken)
    {
        try { return Ok(await connections.GetStatusAsync(cancellationToken)); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = "whatsapp_unavailable", message = ex.Message }); }
    }

    [HttpPost("prepare")]
    [RequirePermission(CrmPermissions.Communication.Write)]
    public async Task<IActionResult> Prepare(CancellationToken cancellationToken)
    {
        try { return Ok(await connections.PrepareAsync(cancellationToken)); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = "whatsapp_unavailable", message = ex.Message }); }
    }

    [HttpPost("disconnect")]
    [RequirePermission(CrmPermissions.Communication.Write)]
    public async Task<IActionResult> Disconnect(CancellationToken cancellationToken)
    {
        try { return Ok(await connections.DisconnectAsync(cancellationToken)); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = "whatsapp_unavailable", message = ex.Message }); }
    }
}
