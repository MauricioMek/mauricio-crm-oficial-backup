using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.WhatsApp;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace M2K.Infrastructure.WhatsApp;

public sealed class EvolutionWhatsAppConnectionService(
    IHttpClientFactory httpClientFactory,
    IApplicationDbContext db,
    ITenantContext tenantContext,
    IConfiguration configuration) : IWhatsAppConnectionService
{
    private static readonly ConcurrentDictionary<string, int> ConnectFailures = new();

    public Task<WhatsAppConnectionSnapshotDto> GetStatusAsync(CancellationToken cancellationToken) =>
        ReadStateAsync(cancellationToken, refreshQr: true);

    public async Task<WhatsAppConnectionSnapshotDto> PrepareAsync(CancellationToken cancellationToken)
    {
        var instance = await InstanceNameAsync(cancellationToken);
        var create = await SendAsync(HttpMethod.Post, "instance/create", new
        {
            instanceName = instance,
            qrcode = true,
            integration = "WHATSAPP-BAILEYS",
            webhook = WebhookBody()
        }, cancellationToken);

        if (create.Status is HttpStatusCode.Conflict or HttpStatusCode.Forbidden)
        {
            await SendAsync(HttpMethod.Post, $"webhook/set/{Uri.EscapeDataString(instance)}", new { webhook = WebhookBody() }, cancellationToken);
        }
        else if (!create.Status.IsSuccess())
        {
            throw new InvalidOperationException("A Evolution não criou a instância do WhatsApp.");
        }

        var state = await ReadStateAsync(cancellationToken, refreshQr: false);
        if (state.IsConnected) return state;

        var connect = await SendAsync(HttpMethod.Get, $"instance/connect/{Uri.EscapeDataString(instance)}", null, cancellationToken);
        var parsed = EvolutionPayload.Read(connect.Body);
        return new WhatsAppConnectionSnapshotDto(
            parsed.Connected,
            parsed.Phone ?? state.ConnectedPhone,
            parsed.Qr ?? state.QrCodeBase64,
            parsed.Pairing ?? state.PairingCode,
            parsed.State ?? state.State,
            instance);
    }

    public async Task<WhatsAppConnectionSnapshotDto> DisconnectAsync(CancellationToken cancellationToken)
    {
        var instance = await InstanceNameAsync(cancellationToken);
        var logout = await SendAsync(HttpMethod.Delete, $"instance/logout/{Uri.EscapeDataString(instance)}", null, cancellationToken);
        if (!logout.Status.IsSuccess() && logout.Status != HttpStatusCode.NotFound)
            throw new InvalidOperationException("Não foi possível desconectar o WhatsApp.");
        ConnectFailures.TryRemove(instance, out _);
        return await ReadStateAsync(cancellationToken, refreshQr: false);
    }

    private async Task<WhatsAppConnectionSnapshotDto> ReadStateAsync(CancellationToken cancellationToken, bool refreshQr)
    {
        var instance = await InstanceNameAsync(cancellationToken);
        var response = await SendAsync(HttpMethod.Get, $"instance/connectionState/{Uri.EscapeDataString(instance)}", null, cancellationToken);
        if (response.Status is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
            return Empty(instance);
        var parsed = EvolutionPayload.Read(response.Body);
        if (parsed.Connected)
        {
            ConnectFailures.TryRemove(instance, out _);
            var phone = parsed.Phone ?? await OwnerPhoneAsync(instance, cancellationToken);
            return new WhatsAppConnectionSnapshotDto(true, phone, null, null, parsed.State ?? "open", instance);
        }

        if (!refreshQr) 
            return new WhatsAppConnectionSnapshotDto(false, parsed.Phone, parsed.Qr, parsed.Pairing, parsed.State, instance);

        var state = parsed.State ?? "close";
        var waiting = state.Equals("connecting", StringComparison.OrdinalIgnoreCase)
            || state.Equals("close", StringComparison.OrdinalIgnoreCase);
        if (!waiting)
            return new WhatsAppConnectionSnapshotDto(false, parsed.Phone, parsed.Qr, parsed.Pairing, parsed.State, instance);

        if (ConnectFailures.TryGetValue(instance, out var failures) && failures >= 6)
        {
            await SendAsync(HttpMethod.Delete, $"instance/logout/{Uri.EscapeDataString(instance)}", null, cancellationToken);
            ConnectFailures[instance] = 0;
        }

        var connect = await SendAsync(HttpMethod.Get, $"instance/connect/{Uri.EscapeDataString(instance)}", null, cancellationToken);
        if (!connect.Status.IsSuccess())
        {
            ConnectFailures.AddOrUpdate(instance, 1, (_, count) => count + 1);
            return new WhatsAppConnectionSnapshotDto(false, parsed.Phone, parsed.Qr, parsed.Pairing, parsed.State, instance);
        }

        var fresh = EvolutionPayload.Read(connect.Body);
        if (fresh.Connected)
        {
            ConnectFailures.TryRemove(instance, out _);
            var phone = fresh.Phone ?? parsed.Phone ?? await OwnerPhoneAsync(instance, cancellationToken);
            return new WhatsAppConnectionSnapshotDto(true, phone, null, null, "open", instance);
        }

        if (string.IsNullOrWhiteSpace(fresh.Qr))
            ConnectFailures.AddOrUpdate(instance, 1, (_, count) => count + 1);
        else
            ConnectFailures.TryRemove(instance, out _);

        return new WhatsAppConnectionSnapshotDto(
            false,
            fresh.Phone ?? parsed.Phone,
            fresh.Qr ?? parsed.Qr,
            fresh.Pairing ?? parsed.Pairing,
            fresh.State ?? parsed.State,
            instance);
    }

    private async Task<string?> OwnerPhoneAsync(string instance, CancellationToken cancellationToken)
    {
        var response = await SendAsync(HttpMethod.Get, $"instance/fetchInstances?instanceName={Uri.EscapeDataString(instance)}", null, cancellationToken);
        return EvolutionPayload.Read(response.Body).Phone;
    }

    private async Task<string> InstanceNameAsync(CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not Guid tenantId)
            throw new InvalidOperationException("Nenhuma empresa ativa.");
        var tenant = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
            ?? throw new InvalidOperationException("Empresa não encontrada.");
        var slug = new string((tenant.Slug ?? "tenant").ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray());
        if (string.IsNullOrWhiteSpace(slug)) slug = tenantId.ToString("N")[..12];
        return $"m2k-{slug}"[..Math.Min(48, $"m2k-{slug}".Length)];
    }

    private object WebhookBody() => new
    {
        enabled = true,
        url = configuration["Evolution:WebhookUrl"] ?? "http://m2k-n8n:5678/webhook/evolution-messages",
        byEvents = false,
        events = new[] { "MESSAGES_UPSERT", "CONNECTION_UPDATE" }
    };

    private async Task<(HttpStatusCode Status, string Body)> SendAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        var baseUrl = configuration["Evolution:BaseUrl"] ?? "http://localhost:8082";
        var apiKey = configuration["Evolution:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("Evolution:ApiKey não está configurada.");
        var client = httpClientFactory.CreateClient(nameof(EvolutionWhatsAppConnectionService));
        client.Timeout = TimeSpan.FromSeconds(20);
        using var request = new HttpRequestMessage(method, $"{baseUrl.TrimEnd('/')}/{path}");
        request.Headers.TryAddWithoutValidation("apikey", apiKey);
        if (body is not null)
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        using var response = await client.SendAsync(request, cancellationToken);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
    }

    private static WhatsAppConnectionSnapshotDto Empty(string instance) =>
        new(false, null, null, null, "close", instance);
}

file static class HttpStatusExtensions
{
    public static bool IsSuccess(this HttpStatusCode status) => (int)status is >= 200 and < 300;
}
