using M2K.Application.Features.Webhooks.WhatsApp;

namespace M2K.Application.Features.Customers;

/// <summary>One customer = one WhatsApp number (tolerant to formatting, country code and the ninth digit).</summary>
public static class CustomerKeys
{
    public const int NewWindowDays = 7;
    public const int RecurringFromOrders = 2;

    /// <summary>The phone match key, or "lead-{id}" when the lead has no valid phone (it still shows up, alone).</summary>
    public static string KeyFor(Guid leadId, string? phone) =>
        WhatsAppPhone.MatchKey(phone) ?? "lead-" + leadId.ToString("N");

    /// <summary>The number to show: the first (most recent) one that has the ninth digit, else the most recent valid one.</summary>
    public static string? BestPhone(IEnumerable<string?> phonesMostRecentFirst)
    {
        var phones = phonesMostRecentFirst.Where(p => !string.IsNullOrWhiteSpace(p)).ToList();
        return phones.FirstOrDefault(p => WhatsAppPhone.Normalize(p) is { Length: 11 })
               ?? phones.FirstOrDefault(p => WhatsAppPhone.Normalize(p) is not null)
               ?? phones.FirstOrDefault();
    }

    /// <summary>Number for wa.me: country code + DDD + number, or null when the phone is invalid.</summary>
    public static string? WhatsappNumber(string? phone)
    {
        var national = WhatsAppPhone.Normalize(phone);
        return national is null ? null : "55" + national;
    }

    /// <summary>"(11) 98888-7777" for display; the raw text when it is not a Brazilian number.</summary>
    public static string? Display(string? phone)
    {
        var national = WhatsAppPhone.Normalize(phone);
        if (national is null) return string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        return national.Length == 11
            ? $"({national[..2]}) {national.Substring(2, 5)}-{national[7..]}"
            : $"({national[..2]}) {national.Substring(2, 4)}-{national[6..]}";
    }

    /// <summary>Normalizes the lead source to the channel the customer really came from.</summary>
    public static string Channel(string? source)
    {
        var value = (source ?? string.Empty).Trim().ToLowerInvariant();
        if (value.Contains("whatsapp")) return "whatsapp";
        if (value.Contains("instagram") || value.Contains("bio")) return "instagram_bio";
        if (value.Contains("qr") || value.Contains("balcao") || value.Contains("balcão")) return "qr_balcao";
        if (value.Contains("catalogo") || value.Contains("catálogo")) return "catalogo";
        if (value.Contains("landing") || value.Contains("form") || value.Contains("site")) return "site";
        return "manual";
    }

    public static string Badge(int totalOrders) => totalOrders >= RecurringFromOrders ? "recorrente" : "novo";
}
