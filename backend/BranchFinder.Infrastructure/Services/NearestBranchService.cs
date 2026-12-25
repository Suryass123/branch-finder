using BranchFinder.Core.DTOs;
using BranchFinder.Core.Interfaces;
using BranchFinder.Core.Models;
using BranchFinder.Core.Utilities;

namespace BranchFinder.Infrastructure.Services;

public sealed class NearestBranchService(
    IBranchRepository branchRepository,
    IGeocodeCacheRepository cacheRepository,
    IGeocodingService geocodingService) : INearestBranchService
{
    public async Task<FindNearestResponse> FindNearestAsync(
        FindNearestRequest request,
        CancellationToken cancellationToken = default)
    {
        var queryAddress = BuildAddressString(request);
        var normalizedKey = HaversineCalculator.NormalizeAddressKey(queryAddress);

        if (string.IsNullOrWhiteSpace(normalizedKey))
        {
            return new FindNearestResponse(
                QueryAddress: queryAddress,
                NearestBranch: null,
                Alternatives: [],
                MatchQuality: MatchQualityValues.Uncertain,
                MatchQualityReason: "Address 1 is required to locate the nearest branch.",
                ResolvedAddress: null,
                ResolvedLatitude: null,
                ResolvedLongitude: null,
                LocationType: null,
                GeocodeSource: geocodingService.IsMockMode ? GeocodeSourceValues.Mock : GeocodeSourceValues.Live,
                IsFromCache: false,
                Warning: "Please provide at least Address Line 1."
            );
        }

        GeocodeResult geocodeResult;
        var isFromCache = false;
        string? warning = null;

        var cached = await cacheRepository.GetAsync(normalizedKey, cancellationToken);
        if (cached is not null && cached.Latitude.HasValue && cached.Longitude.HasValue)
        {
            isFromCache = true;
            geocodeResult = new GeocodeResult(
                Found: true,
                Latitude: cached.Latitude,
                Longitude: cached.Longitude,
                FormattedAddress: cached.FormattedAddress,
                LocationType: cached.LocationType,
                MatchQuality: cached.MatchQuality,
                MatchQualityReason: cached.MatchQualityReason,
                Source: GeocodeSourceValues.Cache,
                Warning: cached.MatchQuality == MatchQualityValues.Uncertain
                    ? "Cached result has low confidence. Verify the address if needed."
                    : null
            );
            warning = geocodeResult.Warning;
        }
        else
        {
            geocodeResult = await geocodingService.GeocodeAsync(queryAddress, cancellationToken);
            warning = geocodeResult.Warning;

            if (geocodeResult.Found && geocodeResult.Latitude.HasValue && geocodeResult.Longitude.HasValue)
            {
                await cacheRepository.SetAsync(
                    new GeocodeCacheEntry(
                        NormalizedAddress: normalizedKey,
                        RawAddress: queryAddress,
                        Latitude: geocodeResult.Latitude,
                        Longitude: geocodeResult.Longitude,
                        FormattedAddress: geocodeResult.FormattedAddress,
                        LocationType: geocodeResult.LocationType,
                        MatchQuality: geocodeResult.MatchQuality,
                        MatchQualityReason: geocodeResult.MatchQualityReason,
                        Source: geocodeResult.Source,
                        CachedAtUtc: DateTimeOffset.UtcNow
                    ),
                    cancellationToken);
            }
        }

        if (!geocodeResult.Found || !geocodeResult.Latitude.HasValue || !geocodeResult.Longitude.HasValue)
        {
            return new FindNearestResponse(
                QueryAddress: queryAddress,
                NearestBranch: null,
                Alternatives: [],
                MatchQuality: MatchQualityValues.Uncertain,
                MatchQualityReason: geocodeResult.MatchQualityReason,
                ResolvedAddress: geocodeResult.FormattedAddress,
                ResolvedLatitude: null,
                ResolvedLongitude: null,
                LocationType: geocodeResult.LocationType,
                GeocodeSource: geocodeResult.Source,
                IsFromCache: isFromCache,
                Warning: warning
            );
        }

        var branches = await branchRepository.GetAllAsync(cancellationToken);
        var maxAlternatives = Math.Clamp(request.MaxAlternatives, 1, 10);

        var ranked = branches
            .Where(b => b.IsCoordinateValid)
            .Select(b => new BranchDistanceDto(
                BranchId: b.Id,
                BranchName: b.Name,
                BranchType: b.Type,
                Latitude: b.Latitude,
                Longitude: b.Longitude,
                DistanceKm: HaversineCalculator.DistanceKm(
                    geocodeResult.Latitude.Value,
                    geocodeResult.Longitude.Value,
                    b.Latitude,
                    b.Longitude),
                District: b.District,
                BranchAddress: b.Address
            ))
            .OrderBy(b => b.DistanceKm)
            .ThenBy(b => b.BranchName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var nearest = ranked.FirstOrDefault();
        if (nearest is not null && string.IsNullOrWhiteSpace(nearest.BranchAddress))
        {
            var resolvedBranchAddress = await ResolveBranchAddressAsync(nearest, cancellationToken);
            if (!string.IsNullOrWhiteSpace(resolvedBranchAddress))
            {
                nearest = nearest with { BranchAddress = resolvedBranchAddress };
            }
        }

        var alternatives = ranked.Skip(1).Take(maxAlternatives).ToList();

        return new FindNearestResponse(
            QueryAddress: queryAddress,
            NearestBranch: nearest,
            Alternatives: alternatives,
            MatchQuality: geocodeResult.MatchQuality,
            MatchQualityReason: geocodeResult.MatchQualityReason,
            ResolvedAddress: geocodeResult.FormattedAddress,
            ResolvedLatitude: geocodeResult.Latitude,
            ResolvedLongitude: geocodeResult.Longitude,
            LocationType: geocodeResult.LocationType,
            GeocodeSource: isFromCache ? GeocodeSourceValues.Cache : geocodeResult.Source,
            IsFromCache: isFromCache,
            Warning: warning
        );
    }

    private static string BuildAddressString(FindNearestRequest request)
    {
        var parts = new[]
        {
            request.AddressLine1,
            request.AddressLine2,
            request.CityOrVillage,
            request.District,
            request.State,
            request.Country
        };

        return string.Join(", ", parts
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p!.Trim()));
    }

    private async Task<string?> ResolveBranchAddressAsync(
        BranchDistanceDto branch,
        CancellationToken cancellationToken)
    {
        var reverseKey = string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            "reverse:{0:F5},{1:F5}",
            branch.Latitude,
            branch.Longitude);

        var cached = await cacheRepository.GetAsync(reverseKey, cancellationToken);
        if (cached is not null && !string.IsNullOrWhiteSpace(cached.FormattedAddress))
        {
            return cached.FormattedAddress;
        }

        var resolved = await geocodingService.ReverseGeocodeAsync(
            branch.Latitude,
            branch.Longitude,
            branch.BranchName,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(resolved))
        {
            await cacheRepository.SetAsync(
                new GeocodeCacheEntry(
                    NormalizedAddress: reverseKey,
                    RawAddress: $"{branch.Latitude:F5},{branch.Longitude:F5}",
                    Latitude: branch.Latitude,
                    Longitude: branch.Longitude,
                    FormattedAddress: resolved,
                    LocationType: "REVERSE_GEOCODE",
                    MatchQuality: MatchQualityValues.Exact,
                    MatchQualityReason: "Reverse-geocoded branch coordinates.",
                    Source: geocodingService.IsMockMode ? GeocodeSourceValues.Mock : GeocodeSourceValues.Live,
                    CachedAtUtc: DateTimeOffset.UtcNow
                ),
                cancellationToken);
        }

        return resolved;
    }
}
