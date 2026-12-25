namespace BranchFinder.Core.DTOs;

public sealed record LocationOptionDto(
    string Code,
    string Name
);

public sealed record StateOptionDto(
    string Code,
    string Name,
    string CountryCode
);

public sealed record DistrictOptionDto(
    string Code,
    string Name,
    string StateCode
);

public sealed record MasterLocationsResponse(
    string DefaultCountry,
    string DefaultState,
    string DefaultDistrict,
    IReadOnlyList<LocationOptionDto> Countries,
    IReadOnlyList<StateOptionDto> States,
    IReadOnlyList<DistrictOptionDto> Districts,
    IReadOnlyList<string> SuggestedVillages
);
