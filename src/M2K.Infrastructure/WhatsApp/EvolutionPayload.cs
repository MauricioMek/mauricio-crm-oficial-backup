using System.Text.Json;

namespace M2K.Infrastructure.WhatsApp;

/// <summary>Reads the QR and connection fields Evolution returns across API versions.</summary>
public static class EvolutionPayload
{
    public static (string? State, bool Connected, string? Phone, string? Qr, string? Pairing) Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return (null, false, null, null, null);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement.ValueKind == JsonValueKind.Array && document.RootElement.GetArrayLength() > 0
            ? document.RootElement[0]
            : document.RootElement;
        var state = First(root, "instance", "state") ?? First(root, "state");
        var phone = Digits(First(root, "instance", "ownerJid") ?? First(root, "ownerJid") ?? First(root, "wuid") ?? First(root, "instance", "wuid"));
        var qr = First(root, "qrcode", "base64") ?? First(root, "base64") ?? First(root, "qrCode", "base64") ?? First(root, "data", "base64");
        var pairing = First(root, "qrcode", "pairingCode") ?? First(root, "pairingCode");
        return (state, string.Equals(state, "open", StringComparison.OrdinalIgnoreCase), phone, NormalizeQr(qr), pairing);
    }

    public static string? NormalizeQr(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.StartsWith("data:image", StringComparison.OrdinalIgnoreCase)
            ? trimmed
            : $"data:image/png;base64,{trimmed}";
    }

    private static string? Digits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var digits = new string(value.Where(char.IsDigit).ToArray());
        return digits.Length >= 10 ? digits : null;
    }

    private static string? First(JsonElement element, params string[] path)
    {
        var current = element;
        foreach (var part in path)
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(part, out current))
                return null;
        }
        return current.ValueKind == JsonValueKind.String ? current.GetString() : null;
    }
}
