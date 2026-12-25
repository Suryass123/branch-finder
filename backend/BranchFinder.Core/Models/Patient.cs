namespace BranchFinder.Core.Models;

public sealed record Patient(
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
