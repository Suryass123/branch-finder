using BranchFinder.Core.Interfaces;
using BranchFinder.Core.Models;

namespace BranchFinder.Infrastructure.Geocoding;

public static class MockGeocoder
{
    private sealed record KnownPlace(
        string[] Keywords,
        double Latitude,
        double Longitude,
        string FormattedAddress,
        string LocationType,
        string MatchQuality,
        string Reason
    );

    private static readonly KnownPlace[] KnownPlaces =
    [
        new(["anna nagar"], 9.9278, 78.1453, "Anna Nagar Main Rd, Madurai, Tamil Nadu 625020, India", "ROOFTOP", MatchQualityValues.Exact, "Mock mode: matched street/locality in Madurai city (Anna Nagar)."),
        new(["west masi", "periyar bus"], 9.9175, 78.1135, "West Masi St, Periyar, Madurai, Tamil Nadu 625001, India", "ROOFTOP", MatchQualityValues.Exact, "Mock mode: matched street address near Periyar Bus Stand, Madurai."),
        new(["alagar kovil", "tallakulam"], 9.9367, 78.1332, "Alagar Kovil Main Rd, Tallakulam, Madurai, Tamil Nadu 625002, India", "RANGE_INTERPOLATED", MatchQualityValues.Exact, "Mock mode: matched arterial road in Tallakulam, Madurai."),
        new(["kalavasal", "bypass road"], 9.9284, 78.0942, "Bypass Rd, Kalavasal, Madurai, Tamil Nadu 625016, India", "RANGE_INTERPOLATED", MatchQualityValues.Exact, "Mock mode: matched Bypass Road corridor in Kalavasal, Madurai."),
        new(["k.k. nagar", "kk nagar", "mattuthavani"], 9.9415, 78.1518, "KK Nagar, Madurai, Tamil Nadu 625020, India", "ROOFTOP", MatchQualityValues.Exact, "Mock mode: matched KK Nagar, Madurai."),
        new(["kottampatti"], 10.1725, 78.3821, "Kottampatti, Madurai District, Tamil Nadu 625103, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched rural village centroid (Kottampatti)."),
        new(["melur"], 10.0326, 78.3385, "Melur, Madurai District, Tamil Nadu 625106, India", "GEOMETRIC_CENTER", MatchQualityValues.ApproximateVillage, "Mock mode: matched town center (Melur)."),
        new(["usilampatti"], 9.9652, 77.7885, "Usilampatti, Madurai District, Tamil Nadu 625532, India", "GEOMETRIC_CENTER", MatchQualityValues.ApproximateVillage, "Mock mode: matched town center (Usilampatti)."),
        new(["vadipatti"], 10.0846, 77.9620, "Vadipatti, Madurai District, Tamil Nadu 625218, India", "GEOMETRIC_CENTER", MatchQualityValues.ApproximateVillage, "Mock mode: matched town center (Vadipatti)."),
        new(["thirumangalam", "tirumangalam"], 9.8235, 77.9866, "Thirumangalam, Madurai District, Tamil Nadu 625706, India", "GEOMETRIC_CENTER", MatchQualityValues.ApproximateVillage, "Mock mode: matched town center (Thirumangalam)."),
        new(["alanganallur"], 10.0478, 78.0873, "Alanganallur, Madurai District, Tamil Nadu 625501, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched village centroid (Alanganallur)."),
        new(["sholavandan"], 10.0214, 77.9606, "Sholavandan, Madurai District, Tamil Nadu 625214, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched village centroid (Sholavandan)."),
        new(["t.kallupatti", "kallupatti"], 9.7216, 77.8542, "T. Kallupatti, Madurai District, Tamil Nadu 625702, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched town/village centroid (T. Kallupatti)."),
        new(["elumalai"], 9.8671, 77.6977, "Elumalai, Madurai District, Tamil Nadu 625535, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched village centroid (Elumalai)."),
        new(["thirupuvanam", "tiruppuvanam"], 9.8257, 78.2568, "Thirupuvanam, Sivaganga District, Tamil Nadu 630611, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched town centroid (Thirupuvanam)."),
        new(["natham"], 10.2252, 78.2293, "Natham, Dindigul District, Tamil Nadu 624401, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched town centroid (Natham)."),
        new(["manamadurai"], 9.6891, 78.4559, "Manamadurai, Sivaganga District, Tamil Nadu 630606, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched town centroid (Manamadurai)."),
        new(["periyakulam"], 10.1191, 77.5479, "Periyakulam, Theni District, Tamil Nadu 625601, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched town centroid (Periyakulam)."),
        new(["theni"], 10.0104, 77.4768, "Theni, Tamil Nadu 625531, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched district headquarters (Theni)."),
        new(["dindigul"], 10.3673, 77.9803, "Dindigul, Tamil Nadu 624001, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched district headquarters (Dindigul)."),
        new(["tirunelveli"], 8.7139, 77.7567, "Tirunelveli, Tamil Nadu 627001, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched district headquarters (Tirunelveli)."),
        new(["coimbatore"], 11.0168, 76.9558, "Coimbatore, Tamil Nadu 641001, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched city centroid (Coimbatore)."),
        new(["salem"], 11.6643, 78.1460, "Salem, Tamil Nadu 636001, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched city centroid (Salem)."),
        new(["chennai"], 13.0827, 80.2707, "Chennai, Tamil Nadu 600001, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched city centroid (Chennai)."),
        new(["pondicherry", "puducherry"], 11.9416, 79.8083, "Puducherry, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched city centroid (Puducherry)."),
        new(["batlagundu"], 10.1638, 77.7589, "Batlagundu, Dindigul District, Tamil Nadu 624202, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched town centroid (Batlagundu)."),
        new(["andipatti"], 10.0018, 77.6161, "Andipatti, Theni District, Tamil Nadu 625512, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched town centroid (Andipatti)."),
        new(["kariapatti"], 9.6738, 78.1022, "Kariapatti, Virudhunagar District, Tamil Nadu 626106, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched town centroid (Kariapatti)."),
        new(["srivilliputhur"], 9.5124, 77.6333, "Srivilliputhur, Virudhunagar District, Tamil Nadu 626125, India", "APPROXIMATE", MatchQualityValues.ApproximateVillage, "Mock mode: matched town centroid (Srivilliputhur).")
    ];

    public static GeocodeResult Resolve(string rawAddress)
    {
        var lower = (rawAddress ?? string.Empty).Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(lower))
        {
            return new GeocodeResult(
                Found: false,
                Latitude: null,
                Longitude: null,
                FormattedAddress: null,
                LocationType: null,
                MatchQuality: MatchQualityValues.Uncertain,
                MatchQualityReason: "Address was empty.",
                Source: GeocodeSourceValues.Mock,
                Warning: "Please enter at least a street, village, or landmark."
            );
        }

        foreach (var place in KnownPlaces)
        {
            if (place.Keywords.Any(lower.Contains))
            {
                var warning = place.MatchQuality == MatchQualityValues.ApproximateVillage
                    ? "Approximate town/village match using DEMO_KEY mock geocoder. Configure a live Google Maps API key for rooftop precision."
                    : null;

                return new GeocodeResult(
                    Found: true,
                    Latitude: place.Latitude,
                    Longitude: place.Longitude,
                    FormattedAddress: place.FormattedAddress,
                    LocationType: place.LocationType,
                    MatchQuality: place.MatchQuality,
                    MatchQualityReason: place.Reason,
                    Source: GeocodeSourceValues.Mock,
                    Warning: warning
                );
            }
        }

        // Vague landmark / missing town fallback -> UNCERTAIN match centered near Madurai district
        if (lower.Contains("banyan") || lower.Contains("colony") || lower.Contains("near") || lower.Length < 18)
        {
            return new GeocodeResult(
                Found: true,
                Latitude: 9.9252,
                Longitude: 78.1198,
                FormattedAddress: "Madurai District (approximate center), Tamil Nadu, India",
                LocationType: "APPROXIMATE",
                MatchQuality: MatchQualityValues.Uncertain,
                MatchQualityReason: "Mock mode: address lacks a recognized street or village name; defaulted to Madurai district center.",
                Source: GeocodeSourceValues.Mock,
                Warning: "Low-confidence match. Please add a Town/Village or verify the address with the patient before confirming."
            );
        }

        return new GeocodeResult(
            Found: true,
            Latitude: 9.9312,
            Longitude: 78.1215,
            FormattedAddress: $"{rawAddress?.Trim()} (Madurai region approximation)",
            LocationType: "APPROXIMATE",
            MatchQuality: MatchQualityValues.ApproximateVillage,
            MatchQualityReason: "Mock mode: no exact mock landmark matched; placed near Madurai city/region center.",
            Source: GeocodeSourceValues.Mock,
            Warning: "DEMO_KEY mock geocoder is active. Add a live GOOGLE_MAPS_API_KEY to resolve exact street coordinates."
        );
    }
}
