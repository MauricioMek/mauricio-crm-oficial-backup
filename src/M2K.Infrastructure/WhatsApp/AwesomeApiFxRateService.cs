using System.Globalization;
using System.Text.Json;
using Foundation.Core.Models;
using M2K.Application.Features.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace M2K.Infrastructure.WhatsApp;

/// <summary>USD/BRL quote from the public AwesomeAPI endpoint. Called only when the admin asks for it.</summary>
public sealed class AwesomeApiFxRateService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<AwesomeApiFxRateService> logger) : IFxRateService
{
    public const string ClientName = nameof(AwesomeApiFxRateService);

    public async Task<OperationResult<FxQuote>> GetUsdBrlAsync(CancellationToken cancellationToken = default)
    {
        var url = configuration["Fx:AwesomeApiUrl"] ?? "https://economia.awesomeapi.com.br/json/last/USD-BRL";
        try
        {
            var client = httpClientFactory.CreateClient(ClientName);
            client.Timeout = TimeSpan.FromSeconds(8);
            using var response = await client.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return OperationResult<FxQuote>.Failure(OperationError.Validation("O serviço de câmbio não respondeu agora. Tente de novo em instantes."));

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var quote = Parse(doc.RootElement);
            return quote is null
                ? OperationResult<FxQuote>.Failure(OperationError.Validation("Resposta de câmbio inesperada."))
                : OperationResult<FxQuote>.Success(quote);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning(ex, "USD/BRL quote unavailable.");
            return OperationResult<FxQuote>.Failure(OperationError.Validation("Não foi possível consultar o câmbio agora."));
        }
    }

    /// <summary>Reads AwesomeAPI's shape: { "USDBRL": { "bid": "5.43", "ask": "5.44", "timestamp": "1699999999" } }.</summary>
    public static FxQuote? Parse(JsonElement root)
    {
        if (!root.TryGetProperty("USDBRL", out var pair)) return null;
        if (!decimal.TryParse(pair.GetProperty("bid").GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var bid) || bid <= 0) return null;
        var ask = decimal.TryParse(pair.TryGetProperty("ask", out var a) ? a.GetString() : null, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedAsk) ? parsedAsk : bid;
        var at = pair.TryGetProperty("timestamp", out var ts) && long.TryParse(ts.GetString(), out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : DateTimeOffset.UtcNow;
        return new FxQuote(bid, ask, at, "AwesomeAPI");
    }
}
