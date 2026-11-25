using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using M2K.Application.Features.Webhooks.WhatsApp;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace M2K_n8n_Saas.Controllers;

/// <summary>
/// Inbound WhatsApp messages relayed by n8n (Evolution API). Server-to-server: no CORS policy on purpose.
/// When <c>WhatsApp:IngressSecret</c> is configured, callers must send it in <c>X-Webhook-Secret</c>.
/// </summary>
[ApiController]
[Route("api/public/webhooks/whatsapp")]
[Route("api/webhooks/whatsapp")]
[AllowAnonymous]
[EnableRateLimiting("public-forms")]
public sealed class PublicWhatsAppController(
    ISender mediator,
    IConfiguration configuration,
    Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Mvc.JsonOptions> jsonOptions,
    ILogger<PublicWhatsAppController> logger) : ControllerBase
{
    /// <summary>
    /// Meta Cloud API handshake: Meta calls this URL with hub.mode=subscribe, hub.verify_token and hub.challenge when the
    /// webhook is registered. The challenge goes back as plain text only when the verify token matches
    /// <c>WhatsApp:Meta:VerifyToken</c>; with no token configured the handshake is always refused.
    /// </summary>
    [HttpGet]
    public IActionResult VerifyMeta(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        var expected = configuration["WhatsApp:Meta:VerifyToken"];
        if (string.IsNullOrEmpty(expected))
            return StatusCode(StatusCodes.Status403Forbidden, new { error = "meta_not_configured", message = "WhatsApp:Meta:VerifyToken não está configurado neste servidor." });
        if (mode != "subscribe" || !SecretsMatch(expected, verifyToken) || string.IsNullOrEmpty(challenge))
            return StatusCode(StatusCodes.Status403Forbidden, new { error = "forbidden", message = "Token de verificação inválido." });
        return Content(challenge, "text/plain");
    }

    /// <summary>
    /// One URL for both senders: the official Meta payload (object = whatsapp_business_account, signed with
    /// X-Hub-Signature-256) and the n8n relay payload (X-Webhook-Secret).
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Receive(
        [FromHeader(Name = "X-Webhook-Secret")] string? providedSecret,
        [FromHeader(Name = "X-Hub-Signature-256")] string? metaSignature,
        CancellationToken cancellationToken)
    {
        string raw;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
            raw = await reader.ReadToEndAsync(cancellationToken);

        JsonDocument document;
        try { document = JsonDocument.Parse(raw); }
        catch (JsonException) { return BadRequest(new { error = "invalid_json", message = "Corpo JSON inválido." }); }

        using (document)
        {
            if (MetaWebhookParser.IsMetaPayload(document.RootElement))
                return await ReceiveMeta(raw, metaSignature, cancellationToken);
        }

        ProcessWhatsAppInboundCommand? command;
        try { command = JsonSerializer.Deserialize<ProcessWhatsAppInboundCommand>(raw, jsonOptions.Value.JsonSerializerOptions); }
        catch (JsonException) { return BadRequest(new { error = "invalid_json", message = "Corpo JSON inválido." }); }
        if (command is null) return BadRequest(new { error = "invalid_json", message = "Corpo JSON inválido." });

        if (!SecretOk(providedSecret))
            return Unauthorized(new { error = "unauthorized", message = "Segredo do webhook inválido." });

        var result = await mediator.Send(command, cancellationToken);
        if (result.IsFailure)
        {
            var body = new { error = result.Error?.Code, message = result.Error?.Message };
            return result.Error?.Code == "not_found" ? NotFound(body) : BadRequest(body);
        }

        return Ok(new
        {
            success = true,
            leadId = result.Value!.LeadId,
            opportunityId = result.Value.OpportunityId,
            isNewLead = result.Value.IsNewLead,
            duplicateMessage = result.Value.IsDuplicateMessage,
            isIgnored = result.Value.IsIgnored,
            automationAllowed = !result.Value.IsIgnored
        });
    }

    private async Task<IActionResult> ReceiveMeta(string raw, string? signature, CancellationToken cancellationToken)
    {
        var appSecret = configuration["WhatsApp:Meta:AppSecret"];
        if (string.IsNullOrEmpty(appSecret))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "meta_not_configured", message = "WhatsApp:Meta:AppSecret não está configurado neste servidor." });
        if (!MetaWebhookSignature.IsValid(appSecret, raw, signature))
        {
            logger.LogWarning("Meta webhook rejected: bad X-Hub-Signature-256.");
            return Unauthorized(new { error = "unauthorized", message = "Assinatura da Meta inválida." });
        }

        var result = await mediator.Send(new ProcessMetaWebhookCommand(raw), cancellationToken);
        // Meta retries on anything but 200, so a payload we cannot use is acknowledged instead of failing.
        return result.IsFailure
            ? Ok(new { success = false, message = result.Error?.Message })
            : Ok(new { success = true, received = result.Value!.Received, processed = result.Value.Processed, unknownNumber = result.Value.UnknownNumber });
    }

    /// <summary>n8n asks this BEFORE calling the AI: ignored numbers get total silence (no AI call, no reply).</summary>
    [HttpPost("ignored")]
    public async Task<IActionResult> Ignored(
        [FromBody] CheckWhatsAppIgnoredQuery query,
        [FromHeader(Name = "X-Webhook-Secret")] string? providedSecret,
        CancellationToken cancellationToken)
    {
        if (!SecretOk(providedSecret))
            return Unauthorized(new { error = "unauthorized", message = "Segredo do webhook inválido." });

        var result = await mediator.Send(query, cancellationToken);
        if (result.IsFailure)
        {
            var body = new { error = result.Error?.Code, message = result.Error?.Message };
            return result.Error?.Code == "not_found" ? NotFound(body) : BadRequest(body);
        }

        return Ok(new { ignored = result.Value });
    }

    /// <summary>n8n loads the company prompt and recent turns before calling the model.</summary>
    [HttpPost("assistant-context")]
    public async Task<IActionResult> AssistantContext(
        [FromBody] GetWhatsAppAssistantContextQuery query,
        [FromHeader(Name = "X-Webhook-Secret")] string? providedSecret,
        CancellationToken cancellationToken)
    {
        if (!SecretOk(providedSecret))
            return Unauthorized(new { error = "unauthorized", message = "Segredo do webhook inválido." });

        var result = await mediator.Send(query, cancellationToken);
        if (result.IsFailure)
        {
            var body = new { error = result.Error?.Code, message = result.Error?.Message };
            return result.Error?.Code == "not_found" ? NotFound(body) : BadRequest(body);
        }

        return Ok(result.Value);
    }

    private bool SecretOk(string? provided)
    {
        var expected = configuration["WhatsApp:IngressSecret"];
        return string.IsNullOrEmpty(expected) || SecretsMatch(expected, provided);
    }

    private static bool SecretsMatch(string expected, string? provided)
    {
        if (string.IsNullOrEmpty(provided)) return false;
        return CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
            SHA256.HashData(Encoding.UTF8.GetBytes(provided)));
    }
}
