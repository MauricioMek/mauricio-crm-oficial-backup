using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Webhooks.WhatsApp;

/// <summary>One customer message taken from the official Meta Cloud API webhook.</summary>
public sealed record MetaInboundMessage(
    string PhoneNumberId,
    string From,
    string? ProfileName,
    string Type,
    string? Text,
    string? MessageId,
    DateTimeOffset? Timestamp);

/// <summary>
/// Reads the payload Meta posts to the webhook: <c>entry[].changes[].value.messages[]</c>. Delivery receipts
/// (<c>statuses</c>) and anything that is not a message are ignored.
/// </summary>
public static class MetaWebhookParser
{
    public const string ObjectName = "whatsapp_business_account";

    public static bool IsMetaPayload(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object
        && root.TryGetProperty("object", out var obj)
        && obj.ValueKind == JsonValueKind.String
        && string.Equals(obj.GetString(), ObjectName, StringComparison.Ordinal);

    public static bool HasStatuses(JsonElement root)
    {
        if (!IsMetaPayload(root) || !root.TryGetProperty("entry", out var entries) || entries.ValueKind != JsonValueKind.Array)
            return false;

        foreach (var entry in entries.EnumerateArray())
        {
            if (!entry.TryGetProperty("changes", out var changes) || changes.ValueKind != JsonValueKind.Array) continue;
            foreach (var change in changes.EnumerateArray())
            {
                if (change.TryGetProperty("value", out var value)
                    && value.ValueKind == JsonValueKind.Object
                    && value.TryGetProperty("statuses", out var statuses)
                    && statuses.ValueKind == JsonValueKind.Array
                    && statuses.GetArrayLength() > 0)
                {
                    return true;
                }
            }
        }
        return false;
    }

    public static IReadOnlyList<MetaInboundMessage> Parse(JsonElement root)
    {
        var result = new List<MetaInboundMessage>();
        if (!IsMetaPayload(root) || !root.TryGetProperty("entry", out var entries) || entries.ValueKind != JsonValueKind.Array)
            return result;

        foreach (var entry in entries.EnumerateArray())
        {
            if (!entry.TryGetProperty("changes", out var changes) || changes.ValueKind != JsonValueKind.Array) continue;
            foreach (var change in changes.EnumerateArray())
            {
                if (!change.TryGetProperty("value", out var value) || value.ValueKind != JsonValueKind.Object) continue;
                var phoneNumberId = Str(value, "metadata", "phone_number_id");
                if (string.IsNullOrWhiteSpace(phoneNumberId)) continue;
                if (!value.TryGetProperty("messages", out var messages) || messages.ValueKind != JsonValueKind.Array) continue;

                var names = ContactNames(value);
                foreach (var message in messages.EnumerateArray())
                {
                    var from = Str(message, "from");
                    if (string.IsNullOrWhiteSpace(from)) continue;
                    var type = Str(message, "type") ?? "unknown";
                    names.TryGetValue(from, out var profileName);
                    result.Add(new MetaInboundMessage(
                        phoneNumberId.Trim(), from.Trim(), profileName, type, TextOf(message, type), Str(message, "id"), TimestampOf(message)));
                }
            }
        }
        return result;
    }

    private static string? TextOf(JsonElement message, string type) => type switch
    {
        "text" => Str(message, "text", "body"),
        "button" => Str(message, "button", "text"),
        "interactive" => Str(message, "interactive", "button_reply", "title") ?? Str(message, "interactive", "list_reply", "title"),
        "image" or "video" or "document" => Str(message, type, "caption") ?? $"[{type}]",
        "audio" or "sticker" or "location" or "contacts" or "reaction" => $"[{type}]",
        _ => $"[{type}]"
    };

    private static DateTimeOffset? TimestampOf(JsonElement message)
    {
        var raw = Str(message, "timestamp");
        return long.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) && seconds > 0
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
    }

    private static Dictionary<string, string> ContactNames(JsonElement value)
    {
        var names = new Dictionary<string, string>();
        if (!value.TryGetProperty("contacts", out var contacts) || contacts.ValueKind != JsonValueKind.Array) return names;
        foreach (var contact in contacts.EnumerateArray())
        {
            var id = Str(contact, "wa_id");
            var name = Str(contact, "profile", "name");
            if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(name)) names[id] = name.Trim();
        }
        return names;
    }

    private static string? Str(JsonElement element, params string[] path)
    {
        var current = element;
        foreach (var part in path)
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(part, out current)) return null;
        }
        return current.ValueKind switch
        {
            JsonValueKind.String => current.GetString(),
            JsonValueKind.Number => current.GetRawText(),
            _ => null
        };
    }
}

/// <summary>X-Hub-Signature-256 is "sha256=" + HMAC-SHA256(rawBody, appSecret) in hex; compared in constant time.</summary>
public static class MetaWebhookSignature
{
    public static string Compute(string appSecret, string rawBody) =>
        "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(appSecret), Encoding.UTF8.GetBytes(rawBody))).ToLowerInvariant();

    public static bool IsValid(string appSecret, string rawBody, string? header)
    {
        if (string.IsNullOrEmpty(header) || !header.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)) return false;
        byte[] provided;
        try { provided = Convert.FromHexString(header["sha256=".Length..]); }
        catch (FormatException) { return false; }
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(appSecret), Encoding.UTF8.GetBytes(rawBody));
        return CryptographicOperations.FixedTimeEquals(expected, provided);
    }
}

public sealed record ProcessMetaWebhookResult(int Received, int Processed, int UnknownNumber, int Ignored);

/// <summary>Feeds every message of a Meta webhook into the same CRM flow the n8n relay uses.</summary>
public sealed record ProcessMetaWebhookCommand(string RawJson) : IRequest<OperationResult<ProcessMetaWebhookResult>>;

public sealed class ProcessMetaWebhookCommandHandler(IApplicationDbContext db, ISender mediator, IMetaAiIngress? ingress = null)
    : IRequestHandler<ProcessMetaWebhookCommand, OperationResult<ProcessMetaWebhookResult>>
{
    public async Task<OperationResult<ProcessMetaWebhookResult>> Handle(ProcessMetaWebhookCommand request, CancellationToken cancellationToken)
    {
        IReadOnlyList<MetaInboundMessage> messages;
        try
        {
            using var document = JsonDocument.Parse(request.RawJson);
            messages = MetaWebhookParser.Parse(document.RootElement);
        }
        catch (JsonException)
        {
            return OperationResult<ProcessMetaWebhookResult>.Failure(OperationError.Validation("Payload da Meta inválido."));
        }

        int processed = 0, unknown = 0, ignored = 0;
        var tenants = new Dictionary<string, Guid?>();
        foreach (var message in messages)
        {
            if (!tenants.TryGetValue(message.PhoneNumberId, out var tenantId))
            {
                tenantId = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
                    .Where(t => t.IsActive && t.MetaPhoneNumberId == message.PhoneNumberId)
                    .Select(t => (Guid?)t.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                tenants[message.PhoneNumberId] = tenantId;
            }
            if (tenantId is null) { unknown++; continue; }

            var phone = WhatsAppPhone.Normalize(message.From);
            if (phone is null) { ignored++; continue; }

            var result = await mediator.Send(new ProcessWhatsAppInboundCommand(
                tenantId.Value, phone, message.ProfileName, message.Text, message.MessageId == null ? null : "meta:" + message.MessageId, message.Timestamp), cancellationToken);
            if (!result.IsSuccess) { ignored++; continue; }
            processed++;
            if (ingress is not null && !result.Value!.IsDuplicateMessage && !result.Value.IsIgnored)
            {
                try
                {
                    var correlationId = Guid.NewGuid().ToString("N");
                    var inboundEvent = new WhatsAppInboundEvent(
                        tenantId.Value,
                        "meta",
                        message.MessageId,
                        null,
                        message.PhoneNumberId,
                        phone,
                        message.Type,
                        message.Text ?? "",
                        message.Timestamp ?? DateTimeOffset.UtcNow,
                        correlationId);

                    await ingress.OnInboundAsync(inboundEvent, cancellationToken);
                }
                catch (Exception) { /* the inbound is already stored; a reply failure must not fail Meta's webhook */ }
            }
        }
        return OperationResult<ProcessMetaWebhookResult>.Success(new ProcessMetaWebhookResult(messages.Count, processed, unknown, ignored));
    }
}
