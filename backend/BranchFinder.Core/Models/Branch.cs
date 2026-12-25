namespace BranchFinder.Core.Models;

public sealed record Branch(
    string Id,
    string Name,
    string Type,
    double Latitude,
    double Longitude,
    string? District,
    string State,
    bool IsCoordinateValid = true,
    string? ValidationNote = null,
    string? Address = null
);
