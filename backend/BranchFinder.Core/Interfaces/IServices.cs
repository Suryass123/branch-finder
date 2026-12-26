using BranchFinder.Core.DTOs;
using BranchFinder.Core.Models;

namespace BranchFinder.Core.Interfaces;

public sealed record GeocodeResult(
    bool Found,
    double? Latitude,
    double? Longitude,
    string? FormattedAddress,
    string? LocationType,
    string MatchQuality,
    string MatchQualityReason,
    string Source,
    string? Warning = null
);

public interface IGeocodingService
{
    Task<GeocodeResult> GeocodeAsync(string address, CancellationToken cancellationToken = default);
    Task<string?> ReverseGeocodeAsync(double latitude, double longitude, string fallbackName, CancellationToken cancellationToken = default);
    bool IsMockMode { get; }
}

public sealed record RoadDistanceEntry(
    int DestinationIndex,
    double DistanceKm,
    double? DurationMinutes
);

public sealed record RoadDistanceResult(
    bool Success,
    IReadOnlyList<RoadDistanceEntry> Entries,
    string? ErrorMessage = null
);

public interface IRoadDistanceService
{
    Task<RoadDistanceResult> GetDrivingDistancesAsync(
        double originLatitude,
        double originLongitude,
        IReadOnlyList<(double Latitude, double Longitude)> destinations,
        CancellationToken cancellationToken = default);
}

public interface INearestBranchService
{
    Task<FindNearestResponse> FindNearestAsync(FindNearestRequest request, CancellationToken cancellationToken = default);
}
