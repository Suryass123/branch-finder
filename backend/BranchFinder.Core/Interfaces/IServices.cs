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

public interface INearestBranchService
{
    Task<FindNearestResponse> FindNearestAsync(FindNearestRequest request, CancellationToken cancellationToken = default);
}
