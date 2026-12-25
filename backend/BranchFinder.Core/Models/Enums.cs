namespace BranchFinder.Core.Models;

public static class MatchQualityValues
{
    public const string Exact = "EXACT";
    public const string ApproximateVillage = "APPROXIMATE_VILLAGE";
    public const string Uncertain = "UNCERTAIN";
}

public static class GeocodeSourceValues
{
    public const string Live = "LIVE";
    public const string Mock = "MOCK";
    public const string Cache = "CACHE";
}

public static class BranchTypeValues
{
    public const string BaseHospital = "Base Hospital";
    public const string CityCenter = "City Center";
    public const string VisionCenter = "Vision Center";
}
