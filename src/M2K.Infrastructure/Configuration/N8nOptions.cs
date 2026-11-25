namespace M2K.Infrastructure.Configuration;

/// <summary>
/// Bound from the "N8n" configuration section. Configures the outbound
/// automation/orchestration client. n8n is an orchestration layer only —
/// it never owns business rules or data.
/// </summary>
public class N8nOptions
{
    public const string SectionName = "N8n";

    /// <summary>Base URL of the n8n instance / webhook root. Empty disables calls.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Optional API key/secret sent with outbound requests.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Master switch; when false the client no-ops.</summary>
    public bool Enabled { get; set; }
}
