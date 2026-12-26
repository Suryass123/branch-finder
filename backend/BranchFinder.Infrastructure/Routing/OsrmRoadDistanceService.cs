using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using BranchFinder.Core.Interfaces;
using BranchFinder.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace BranchFinder.Infrastructure.Routing;

public sealed class OsrmRoadDistanceService : IRoadDistanceService
{
    private readonly HttpClient _httpClient;
    private readonly RoutingOptions _options;

    public OsrmRoadDistanceService(HttpClient httpClient, IOptions<RoutingOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<RoadDistanceResult> GetDrivingDistancesAsync(
        double originLatitude,
        double originLongitude,
        IReadOnlyList<(double Latitude, double Longitude)> destinations,
        CancellationToken cancellationToken = default)
    {
        if (destinations.Count == 0)
        {
            return new RoadDistanceResult(true, []);
        }

        // OSRM expects coordinates in longitude,latitude order.
        var coordinates = new List<string>(destinations.Count + 1)
        {
            FormatCoordinate(originLongitude, originLatitude)
        };

        var destinationIndices = new List<string>(destinations.Count);
        for (var i = 0; i < destinations.Count; i++)
        {
            var dest = destinations[i];
            coordinates.Add(FormatCoordinate(dest.Longitude, dest.Latitude));
            destinationIndices.Add((i + 1).ToString(CultureInfo.InvariantCulture));
        }

        var baseUrl = _options.OsrmBaseUrl.TrimEnd('/');
        var url =
            $"{baseUrl}/table/v1/driving/{string.Join(';', coordinates)}" +
            $"?sources=0&destinations={string.Join(';', destinationIndices)}&annotations=distance,duration";

        OsrmTableResponse? payload;
        try
        {
            payload = await _httpClient.GetFromJsonAsync<OsrmTableResponse>(url, cancellationToken);
        }
        catch (Exception ex)
        {
            return new RoadDistanceResult(
                false,
                [],
                $"Unable to calculate road distances via OSRM: {ex.Message}");
        }

        if (payload is null ||
            !string.Equals(payload.Code, "Ok", StringComparison.OrdinalIgnoreCase) ||
            payload.Distances is not { Count: > 0 } ||
            payload.Distances[0] is null)
        {
            var code = payload?.Code ?? "EMPTY_RESPONSE";
            var message = string.IsNullOrWhiteSpace(payload?.Message) ? string.Empty : $" ({payload.Message})";
            return new RoadDistanceResult(
                false,
                [],
                $"Road routing service returned status '{code}'{message}.");
        }

        var distanceRow = payload.Distances[0];
        var durationRow = payload.Durations is { Count: > 0 } ? payload.Durations[0] : null;
        var entries = new List<RoadDistanceEntry>(destinations.Count);

        for (var i = 0; i < destinations.Count && i < distanceRow.Count; i++)
        {
            var meters = distanceRow[i];
            if (!meters.HasValue || double.IsNaN(meters.Value) || double.IsInfinity(meters.Value))
            {
                continue;
            }

            var distanceKm = Math.Round(meters.Value / 1000.0, 2);
            double? durationMinutes = null;
            if (durationRow is not null && i < durationRow.Count && durationRow[i].HasValue)
            {
                var seconds = durationRow[i]!.Value;
                if (!double.IsNaN(seconds) && !double.IsInfinity(seconds))
                {
                    durationMinutes = Math.Round(seconds / 60.0, 1);
                }
            }

            entries.Add(new RoadDistanceEntry(i, distanceKm, durationMinutes));
        }

        if (entries.Count == 0)
        {
            return new RoadDistanceResult(
                false,
                [],
                "No drivable road routes were found to the nearby branches.");
        }

        return new RoadDistanceResult(true, entries);
    }

    private static string FormatCoordinate(double longitude, double latitude)
        => string.Format(CultureInfo.InvariantCulture, "{0:F6},{1:F6}", longitude, latitude);

    private sealed class OsrmTableResponse
    {
        [JsonPropertyName("code")]
        public string? Code { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("distances")]
        public List<List<double?>?>? Distances { get; set; }

        [JsonPropertyName("durations")]
        public List<List<double?>?>? Durations { get; set; }
    }
}
