namespace BranchFinder.Core.Models;

public sealed record GeocodeCacheEntry(
    string NormalizedAddress,
    string RawAddress,
    double? Latitude,
    double? Longitude,
    string? FormattedAddress,
    string? LocationType,
    string MatchQuality,
    string MatchQualityReason,
    string Source,
    DateTimeOffset CachedAtUtc
);
