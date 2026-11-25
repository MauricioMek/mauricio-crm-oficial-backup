using System.Net.Http.Json;
using M2K.Application.Common.Interfaces;
using M2K.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace M2K.Infrastructure.Automation;

/// <summary>
/// Default <see cref="IExternalAutomationClient"/> that forwards events to n8n
/// via HTTP. Deliberately fire-and-forward and side-effect only: the backend
/// stays the source of truth, n8n only orchestrates downstream automation.
/// No-ops safely when disabled or unconfigured.
/// </summary>
public sealed class N8nAutomationClient(
    HttpClient httpClient,
    IOptions<N8nOptions> options,
    ILogger<N8nAutomationClient> logger) : IExternalAutomationClient
{
    private readonly N8nOptions _options = options.Value;

    public async Task PublishEventAsync(string eventName, object payload, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            logger.LogDebug("n8n automation disabled; skipping event {EventName}.", eventName);
            return;
        }

        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                $"webhook/{eventName}",
                payload,
                cancellationToken);

            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            // Automation failures must never break the core request.
            logger.LogError(ex, "Failed to publish event {EventName} to n8n.", eventName);
        }
    }
}
