namespace BranchFinder.Core.DTOs;

public sealed record PatientDto(
    string Id,
    string PatientCode,
    string FullName,
    string? Phone,
    string AddressLine1,
    string? AddressLine2,
    string? CityOrVillage,
    string District,
    string State,
    string Country,
    DateTimeOffset CreatedAtUtc
);

public sealed record CreatePatientRequest(
    string FullName,
    string? Phone,
    string AddressLine1,
    string? AddressLine2,
    string? CityOrVillage,
    string? District,
    string? State,
    string? Country
);
