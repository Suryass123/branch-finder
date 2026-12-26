namespace BranchFinder.Core.DTOs;

public sealed record BranchDto(
    string Id,
    string Name,
    string Type,
    double Latitude,
    double Longitude,
    string? District,
    string State,
    bool IsCoordinateValid,
    string? ValidationNote,
    string? Address = null
);

public sealed record FindNearestRequest(
    string AddressLine1,
    string? AddressLine2,
    string? CityOrVillage,
    string? District,
    string? State,
    string? Country,
    string? PatientId = null,
    int MaxAlternatives = 4
);

public sealed record BranchDistanceDto(
    string BranchId,
    string BranchName,
    string BranchType,
    double Latitude,
    double Longitude,
    double DistanceKm,
    string? District,
    string? BranchAddress = null,
    double? DurationMinutes = null
);

public sealed record FindNearestResponse(
    string QueryAddress,
    BranchDistanceDto? NearestBranch,
    IReadOnlyList<BranchDistanceDto> Alternatives,
    string MatchQuality,
    string MatchQualityReason,
    string? ResolvedAddress,
    double? ResolvedLatitude,
    double? ResolvedLongitude,
    string? LocationType,
    string GeocodeSource,
    bool IsFromCache,
    string? Warning,
    string DistanceMode = "ROAD"
);
