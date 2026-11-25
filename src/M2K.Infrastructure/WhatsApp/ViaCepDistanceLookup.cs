using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace M2K.Infrastructure.WhatsApp;

public sealed class ViaCepDistanceLookup(IHttpClientFactory httpClientFactory, IApplicationDbContext db) : IDeliveryDistanceLookup, IZipAddressLookup
{
    private const decimal RouteFactor = 1.3m;
    private const decimal MinimumKm = 0.8m;
    private const decimal MaximumKm = 80m;

    public async Task<decimal?> DistanceKmAsync(Guid tenantId, string originZip, string destinationZip, CancellationToken cancellationToken)
    {
        if (originZip == destinationZip) return MinimumKm;
        var now = DateTime.UtcNow;
        var cached = await db.DeliveryDistanceCaches.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.OriginZipCode == originZip && x.DestinationZipCode == destinationZip && x.ExpiresAtUtc > now, cancellationToken);
        if (cached is not null) return cached.DistanceKm;

        var distance = await TryMeasureAsync(originZip, destinationZip, cancellationToken)
            ?? WhatsAppFreight.FallbackDistanceKm(originZip, destinationZip);
        var expires = now.AddDays(30);
        var row = await db.DeliveryDistanceCaches.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.OriginZipCode == originZip && x.DestinationZipCode == destinationZip, cancellationToken);
        if (row is null)
            db.DeliveryDistanceCaches.Add(new DeliveryDistanceCache(tenantId, originZip, destinationZip, distance, expires));
        else
            row.Refresh(distance, expires);
        await db.SaveChangesAsync(cancellationToken);
        return distance;
    }

    public async Task<ZipAddress?> LookupAsync(string zip, CancellationToken cancellationToken)
    {
        try
        {
            var http = httpClientFactory.CreateClient(nameof(ViaCepDistanceLookup));
            http.Timeout = TimeSpan.FromSeconds(6);
            var via = await http.GetFromJsonAsync<ViaCepBody>($"https://viacep.com.br/ws/{zip}/json/", cancellationToken);
            if (via is null || via.Erro) return null;
            return new ZipAddress(via.Logradouro ?? string.Empty, via.Bairro ?? string.Empty, via.Localidade ?? string.Empty, via.Uf ?? string.Empty);
        }
        catch (OperationCanceledException) { throw; }
        catch { return null; }
    }

    private async Task<decimal?> TryMeasureAsync(string originZip, string destinationZip, CancellationToken cancellationToken)
    {
        try
        {
            var http = httpClientFactory.CreateClient(nameof(ViaCepDistanceLookup));
            var origin = await LocateAsync(http, originZip, cancellationToken);
            var destination = await LocateAsync(http, destinationZip, cancellationToken);
            if (origin is null || destination is null) return null;
            var straight = HaversineKm(origin.Value, destination.Value);
            var routed = Math.Clamp(straight * RouteFactor, MinimumKm, MaximumKm);
            return decimal.Round(routed, 2);
        }
        catch (OperationCanceledException) { throw; }
        catch { return null; }
    }

    private static async Task<(double Lat, double Lon)?> LocateAsync(HttpClient http, string zip, CancellationToken cancellationToken)
    {
        var via = await http.GetFromJsonAsync<ViaCepBody>($"https://viacep.com.br/ws/{zip}/json/", cancellationToken);
        if (via is null || via.Erro) return null;
        var query = $"{via.Logradouro}, {via.Localidade}, {via.Uf}, Brasil";
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://nominatim.openstreetmap.org/search?format=jsonv2&limit=1&countrycodes=br&q=" + Uri.EscapeDataString(query));
        request.Headers.TryAddWithoutValidation("User-Agent", "M2K-SaaS/1.0 (whatsapp-freight)");
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode) return null;
        var hits = await response.Content.ReadFromJsonAsync<List<NominatimHit>>(cancellationToken);
        var hit = hits?.FirstOrDefault();
        if (hit is null || !double.TryParse(hit.Lat, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) || !double.TryParse(hit.Lon, NumberStyles.Float, CultureInfo.InvariantCulture, out var lon))
            return null;
        return (lat, lon);
    }

    private static decimal HaversineKm((double Lat, double Lon) a, (double Lat, double Lon) b)
    {
        const double earth = 6371d;
        var dLat = Degrees(b.Lat - a.Lat);
        var dLon = Degrees(b.Lon - a.Lon);
        var h = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + Math.Cos(Degrees(a.Lat)) * Math.Cos(Degrees(b.Lat)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return (decimal)(2 * earth * Math.Asin(Math.Min(1, Math.Sqrt(h))));
    }

    private static double Degrees(double value) => value * Math.PI / 180d;

    private sealed class ViaCepBody
    {
        public string? Logradouro { get; set; }
        public string? Bairro { get; set; }
        public string? Localidade { get; set; }
        public string? Uf { get; set; }
        [JsonPropertyName("erro")] public bool Erro { get; set; }
    }

    private sealed class NominatimHit
    {
        public string? Lat { get; set; }
        public string? Lon { get; set; }
    }
}
