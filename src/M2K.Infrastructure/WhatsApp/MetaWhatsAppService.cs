using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Messaging;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace M2K.Infrastructure.WhatsApp;

/// <summary>
/// Official WhatsApp Cloud API client: POST {GraphBaseUrl}/{version}/{phoneNumberId}/messages with a Bearer token.
/// While <c>WhatsApp:Meta:AccessToken</c> is empty it runs as a safe mock: nothing leaves the server, nothing is counted.
/// </summary>
public sealed class MetaWhatsAppService(
    IApplicationDbContext db,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<MetaWhatsAppService> logger) : IMetaWhatsAppService
{
    public const string ClientName = nameof(MetaWhatsAppService);

    public async Task<OperationResult<MetaSendResult>> SendTextAsync(Guid tenantId, string toPhone, string text, CancellationToken cancellationToken = default)
    {
        var national = WhatsAppPhone.Normalize(toPhone);
        if (national is null)
            return OperationResult<MetaSendResult>.Failure(OperationError.Validation("Telefone do WhatsApp inválido."));

        var tenant = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == tenantId && t.IsActive)
            .Select(t => new { t.WhatsappChannel, t.MetaPhoneNumberId, t.AllowOverquota, t.MessageTier1Limit })
            .FirstOrDefaultAsync(cancellationToken);
        if (tenant is null)
            return OperationResult<MetaSendResult>.Failure(OperationError.NotFound("Empresa não encontrada."));
        if (tenant.WhatsappChannel != MessagingChannels.Meta || string.IsNullOrWhiteSpace(tenant.MetaPhoneNumberId))
            return OperationResult<MetaSendResult>.Failure(OperationError.Validation("O canal Meta não está ativo para esta empresa."));

        // Overquota policy: without permission to exceed, automatic sending stops at the end of the first band and the
        // merchant keeps answering by hand. The same code goes back to n8n and to the panel.
        if (!tenant.AllowOverquota
            && await MessageUsageRecorder.CurrentCountAsync(db, tenantId, DateTimeOffset.UtcNow, cancellationToken) >= tenant.MessageTier1Limit)
        {
            return OperationResult<MetaSendResult>.Failure(new OperationError("quota_exceeded",
                "A franquia mensal de mensagens acabou e o envio acima dela não está liberado. O atendimento manual continua normal."));
        }

        // The business account is locked upstream (131031). Simulation runs the product cycle and never calls Graph.
        // The flag is ignored in Production so a copied appsettings cannot fake deliveries there.
        var environment = configuration["ASPNETCORE_ENVIRONMENT"];
        var simulation = configuration.GetValue("WhatsApp:Meta:SimulationMode", false)
            && !string.Equals(environment, "Production", StringComparison.OrdinalIgnoreCase);
        if (simulation)
        {
            var simulatedId = "sim-" + Guid.NewGuid().ToString("N")[..12];
            var message = new CommunicationMessage(
                CommunicationChannel.WhatsApp,
                MessageDirection.Outbound,
                "whatsapp-business",
                national,
                text.Trim(),
                $"[SIMULAÇÃO] meta:{simulatedId}")
            {
                TenantId = tenantId
            };
            message.MarkSimulated();
            db.CommunicationMessages.Add(message);
            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Meta simulation: message to {Phone} was recorded locally and not sent to Graph.", "***" + national[^4..]);
            return OperationResult<MetaSendResult>.Success(new MetaSendResult(
                simulatedId,
                Mocked: true,
                Simulated: true,
                SimulatedAtUtc: DateTimeOffset.UtcNow,
                TenantId: tenantId,
                SimulatedResponse: text));
        }

        var token = configuration["WhatsApp:Meta:AccessToken"];
        if (string.IsNullOrWhiteSpace(token))
        {
            logger.LogWarning("Meta WhatsApp token not configured: message to {Phone} was NOT sent (mock mode).", "***" + national[^4..]);
            return OperationResult<MetaSendResult>.Success(new MetaSendResult("mock-" + Guid.NewGuid().ToString("N")[..12], true));
        }

        var baseUrl = (configuration["WhatsApp:Meta:GraphBaseUrl"] ?? "https://graph.facebook.com").TrimEnd('/');
        var version = configuration["WhatsApp:Meta:GraphVersion"] ?? "v21.0";
        var url = $"{baseUrl}/{version}/{tenant.MetaPhoneNumberId}/messages";
        var payload = JsonSerializer.Serialize(new
        {
            messaging_product = "whatsapp",
            recipient_type = "individual",
            to = "55" + national,
            type = "text",
            text = new { preview_url = false, body = text }
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(payload, Encoding.UTF8, "application/json") };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try
        {
            using var response = await httpClientFactory.CreateClient(ClientName).SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Meta Graph API refused the message ({Status}): {Body}", (int)response.StatusCode, Truncate(body));
                return OperationResult<MetaSendResult>.Failure(OperationError.Validation("A Meta recusou a mensagem: " + ErrorMessage(body)));
            }

            await MessageUsageRecorder.RecordAsync(db, tenantId, DateTimeOffset.UtcNow, cancellationToken);
            return OperationResult<MetaSendResult>.Success(new MetaSendResult(MessageId(body), false));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Meta Graph API unreachable.");
            return OperationResult<MetaSendResult>.Failure(OperationError.Validation("Não foi possível falar com a Meta agora. Tente de novo."));
        }
    }

    private static string? MessageId(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.TryGetProperty("messages", out var messages) && messages.ValueKind == JsonValueKind.Array && messages.GetArrayLength() > 0
                && messages[0].TryGetProperty("id", out var id) ? id.GetString() : null;
        }
        catch (JsonException) { return null; }
    }

    private static string ErrorMessage(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var error) && error.TryGetProperty("message", out var message))
                return Truncate(message.GetString() ?? "erro desconhecido");
        }
        catch (JsonException) { /* not json */ }
        return "erro desconhecido";
    }

    private static string Truncate(string value) => value.Length <= 300 ? value : value[..300];
}
