namespace BranchFinder.Infrastructure.Configuration;

public sealed class GoogleMapsOptions
{
    public const string SectionName = "GoogleMaps";

    public string ApiKey { get; set; } = "DEMO_KEY";
    public string Region { get; set; } = "in";
    public string Components { get; set; } = "country:IN";
    public string BaseUrl { get; set; } = "https://maps.googleapis.com/maps/api/geocode/json";
}

public sealed class DataStorageOptions
{
    public const string SectionName = "DataStorage";

    public string DataDirectory { get; set; } = "Data";
    public string SeedBranchesCsvPath { get; set; } = "../../seed/branches.csv";
    public bool DisableGeocodeCache { get; set; } = false;
}

public sealed class RoutingOptions
{
    public const string SectionName = "Routing";

    public string OsrmBaseUrl { get; set; } = "https://router.project-osrm.org";
    public int CandidateCount { get; set; } = 15;
}
