using System.Net.Http.Json;
using System.Text.Json.Serialization;
using BranchFinder.Core.Interfaces;
using BranchFinder.Core.Models;
using BranchFinder.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace BranchFinder.Infrastructure.Geocoding;

public sealed class GoogleMapsGeocodingService : IGeocodingService
{
    private static readonly HashSet<string> VillageLikeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "locality",
        "sublocality",
        "sublocality_level_1",
        "sublocality_level_2",
        "neighborhood",
        "postal_code",
        "administrative_area_level_3",
        "administrative_area_level_4"
    };

    private static readonly HashSet<string> BroadAreaTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "administrative_area_level_1",
        "administrative_area_level_2",
        "country"
    };

    private readonly HttpClient _httpClient;
    private readonly GoogleMapsOptions _options;
    private readonly string _effectiveApiKey;

    public GoogleMapsGeocodingService(HttpClient httpClient, IOptions<GoogleMapsOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;

        var envKey = Environment.GetEnvironmentVariable("GOOGLE_MAPS_API_KEY");
        _effectiveApiKey = !string.IsNullOrWhiteSpace(envKey)
            ? envKey.Trim()
            : (_options.ApiKey ?? string.Empty).Trim();
    }

    public bool IsMockMode =>
        string.IsNullOrWhiteSpace(_effectiveApiKey) ||
        string.Equals(_effectiveApiKey, "DEMO_KEY", StringComparison.OrdinalIgnoreCase);

    public async Task<GeocodeResult> GeocodeAsync(string address, CancellationToken cancellationToken = default)
    {
        if (IsMockMode)
        {
            return MockGeocoder.Resolve(address);
        }

        var url =
            $"{_options.BaseUrl}?address={Uri.EscapeDataString(address)}" +
            $"&region={Uri.EscapeDataString(_options.Region)}" +
            $"&components={Uri.EscapeDataString(_options.Components)}" +
            $"&key={Uri.EscapeDataString(_effectiveApiKey)}";

        GoogleGeocodeApiResponse? payload;
        try
        {
            payload = await _httpClient.GetFromJsonAsync<GoogleGeocodeApiResponse>(url, cancellationToken);
        }
        catch (Exception ex)
        {
            return new GeocodeResult(
                Found: false,
                Latitude: null,
                Longitude: null,
                FormattedAddress: null,
                LocationType: null,
                MatchQuality: MatchQualityValues.Uncertain,
                MatchQualityReason: $"Google Maps Geocoding API request failed: {ex.Message}",
                Source: GeocodeSourceValues.Live,
                Warning: "Unable to reach Google Maps Geocoding API. Check network access and API key configuration."
            );
        }

        if (payload is null || !string.Equals(payload.Status, "OK", StringComparison.OrdinalIgnoreCase) || payload.Results is not { Count: > 0 })
        {
            var status = payload?.Status ?? "EMPTY_RESPONSE";
            var details = string.IsNullOrWhiteSpace(payload?.ErrorMessage) ? string.Empty : $" ({payload.ErrorMessage})";
            return new GeocodeResult(
                Found: false,
                Latitude: null,
                Longitude: null,
                FormattedAddress: null,
                LocationType: null,
                MatchQuality: MatchQualityValues.Uncertain,
                MatchQualityReason: $"Google Maps returned status '{status}'{details}.",
                Source: GeocodeSourceValues.Live,
                Warning: "Address could not be resolved reliably. Try adding a village/town or landmark."
            );
        }

        var top = payload.Results[0];
        var location = top.Geometry?.Location;
        if (location is null)
        {
            return new GeocodeResult(
                Found: false,
                Latitude: null,
                Longitude: null,
                FormattedAddress: top.FormattedAddress,
                LocationType: top.Geometry?.LocationType,
                MatchQuality: MatchQualityValues.Uncertain,
                MatchQualityReason: "Google Maps response did not include latitude/longitude coordinates.",
                Source: GeocodeSourceValues.Live
            );
        }

        var (quality, reason, warning) = ClassifyMatchQuality(top);

        return new GeocodeResult(
            Found: true,
            Latitude: location.Lat,
            Longitude: location.Lng,
            FormattedAddress: top.FormattedAddress,
            LocationType: top.Geometry?.LocationType,
            MatchQuality: quality,
            MatchQualityReason: reason,
            Source: GeocodeSourceValues.Live,
            Warning: warning
        );
    }

    public async Task<string?> ReverseGeocodeAsync(
        double latitude,
        double longitude,
        string fallbackName,
        CancellationToken cancellationToken = default)
    {
        if (IsMockMode)
        {
            return $"{fallbackName} (Mock address — {latitude:F5}, {longitude:F5})";
        }

        var latLng = string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            "{0},{1}",
            latitude,
            longitude);

        var url =
            $"{_options.BaseUrl}?latlng={Uri.EscapeDataString(latLng)}" +
            $"&region={Uri.EscapeDataString(_options.Region)}" +
            $"&key={Uri.EscapeDataString(_effectiveApiKey)}";

        try
        {
            var payload = await _httpClient.GetFromJsonAsync<GoogleGeocodeApiResponse>(url, cancellationToken);
            if (payload is not null &&
                string.Equals(payload.Status, "OK", StringComparison.OrdinalIgnoreCase) &&
                payload.Results is { Count: > 0 })
            {
                return payload.Results[0].FormattedAddress;
            }
        }
        catch
        {
            // Fall through to null so caller can display a graceful fallback.
        }

        return null;
    }

    private static (string Quality, string Reason, string? Warning) ClassifyMatchQuality(GoogleGeocodeResultItem result)
    {
        var locationType = (result.Geometry?.LocationType ?? string.Empty).ToUpperInvariant();
        var types = result.Types ?? [];
        var isPartial = result.PartialMatch == true;

        if (!isPartial && locationType is "ROOFTOP" or "RANGE_INTERPOLATED")
        {
            return (
                MatchQualityValues.Exact,
                $"Exact street/building match ({locationType}).",
                null
            );
        }

        var hasVillageOrLocality = types.Any(VillageLikeTypes.Contains);
        var isBroadOnly = types.Count > 0 && types.All(BroadAreaTypes.Contains);

        if (isBroadOnly)
        {
            return (
                MatchQualityValues.Uncertain,
                $"Matched only a broad administrative region ({string.Join(", ", types)}).",
                "Address matched only a district/state level area. Please verify village or street details."
            );
        }

        if (hasVillageOrLocality || locationType is "GEOMETRIC_CENTER")
        {
            var reason = isPartial
                ? $"Partial match resolved at town/village level ({locationType})."
                : $"Town/village/locality level match ({locationType}).";
            var warning = isPartial
                ? "Google Maps reported a partial match. Confirm the town/village with the patient."
                : null;
            return (MatchQualityValues.ApproximateVillage, reason, warning);
        }

        return (
            MatchQualityValues.Uncertain,
            $"Ambiguous or low-precision geocode result ({locationType}, partial={isPartial}).",
            "Low-confidence match. Double-check the address details before assigning a branch."
        );
    }

    private sealed class GoogleGeocodeApiResponse
    {
        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("error_message")]
        public string? ErrorMessage { get; set; }

        [JsonPropertyName("results")]
        public List<GoogleGeocodeResultItem>? Results { get; set; }
    }

    private sealed class GoogleGeocodeResultItem
    {
        [JsonPropertyName("formatted_address")]
        public string? FormattedAddress { get; set; }

        [JsonPropertyName("partial_match")]
        public bool? PartialMatch { get; set; }

        [JsonPropertyName("types")]
        public List<string>? Types { get; set; }

        [JsonPropertyName("geometry")]
        public GoogleGeometry? Geometry { get; set; }
    }

    private sealed class GoogleGeometry
    {
        [JsonPropertyName("location_type")]
        public string? LocationType { get; set; }

        [JsonPropertyName("location")]
        public GoogleLatLng? Location { get; set; }
    }

    private sealed class GoogleLatLng
    {
        [JsonPropertyName("lat")]
        public double Lat { get; set; }

        [JsonPropertyName("lng")]
        public double Lng { get; set; }
    }
}
