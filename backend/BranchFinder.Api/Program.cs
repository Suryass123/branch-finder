using BranchFinder.Core.DTOs;
using BranchFinder.Core.Interfaces;
using BranchFinder.Core.Models;
using BranchFinder.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddInfrastructure(builder.Configuration, builder.Environment.ContentRootPath);

var app = builder.Build();

app.UseCors("AllowAll");
app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.WithTitle("Aravind Nearest Branch Finder API");
});

var api = app.MapGroup("/api");

api.MapGet("/health", async (IBranchRepository branchRepository, IPatientRepository patientRepository, IGeocodingService geocodingService, CancellationToken ct) =>
{
    var branches = await branchRepository.GetAllAsync(ct);
    var patients = await patientRepository.GetAllAsync(ct);
    return Results.Ok(new
    {
        status = "ok",
        //geocodeMode = geocodingService.IsMockMode ? GeocodeSourceValues.Mock : GeocodeSourceValues.Live,
        geocodeMode = GeocodeSourceValues.Mock,
        branchCount = branches.Count,
        validBranchCount = branches.Count(b => b.IsCoordinateValid),
        patientCount = patients.Count
    });
})
.WithName("GetHealth")
.WithTags("System");

api.MapGet("/branches", async (IBranchRepository branchRepository, CancellationToken ct) =>
{
    var branches = await branchRepository.GetAllAsync(ct);
    var dtos = branches
        .OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
        .Select(b => new BranchDto(
            b.Id, b.Name, b.Type, b.Latitude, b.Longitude,
            b.District, b.State, b.IsCoordinateValid, b.ValidationNote, b.Address))
        .ToList();

    return Results.Ok(dtos);
})
.WithName("GetBranches")
.WithTags("Branches");

api.MapPost("/branches/find-nearest", async (
    FindNearestRequest request,
    INearestBranchService nearestBranchService,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.AddressLine1))
    {
        return Results.BadRequest(new { error = "AddressLine1 is required." });
    }

    var response = await nearestBranchService.FindNearestAsync(request, ct);
    return Results.Ok(response);
})
.WithName("FindNearestBranch")
.WithTags("Branches");

api.MapGet("/master/locations", () =>
{
    var response = new MasterLocationsResponse(
        DefaultCountry: "India",
        DefaultState: "Tamil Nadu",
        DefaultDistrict: "Madurai",
        Countries:
        [
            new LocationOptionDto("IN", "India")
        ],
        States:
        [
            new StateOptionDto("TN", "Tamil Nadu", "IN"),
            new StateOptionDto("PY", "Puducherry", "IN"),
            new StateOptionDto("AP", "Andhra Pradesh", "IN"),
            new StateOptionDto("KL", "Kerala", "IN"),
            new StateOptionDto("KA", "Karnataka", "IN")
        ],
        Districts:
        [
            new DistrictOptionDto("MDU", "Madurai", "TN"),
            new DistrictOptionDto("DGL", "Dindigul", "TN"),
            new DistrictOptionDto("THN", "Theni", "TN"),
            new DistrictOptionDto("SVG", "Sivaganga", "TN"),
            new DistrictOptionDto("VRD", "Virudhunagar", "TN"),
            new DistrictOptionDto("RMD", "Ramanathapuram", "TN"),
            new DistrictOptionDto("TNV", "Tirunelveli", "TN"),
            new DistrictOptionDto("TTK", "Thoothukudi", "TN"),
            new DistrictOptionDto("CBE", "Coimbatore", "TN"),
            new DistrictOptionDto("TPR", "Tiruppur", "TN"),
            new DistrictOptionDto("SLM", "Salem", "TN"),
            new DistrictOptionDto("CHN", "Chennai", "TN"),
            new DistrictOptionDto("PY", "Puducherry", "PY"),
            new DistrictOptionDto("TPT", "Tirupati", "AP"),
            new DistrictOptionDto("PKD", "Palakkad", "KL"),
            new DistrictOptionDto("BLR", "Bengaluru Urban", "KA")
        ],
        SuggestedVillages:
        [
            "Madurai",
            "Melur",
            "Usilampatti",
            "Vadipatti",
            "Thirumangalam",
            "Alanganallur",
            "Sholavandan",
            "T.Kallupatti",
            "Elumalai",
            "Kottampatti",
            "Thirupuvanam",
            "Manamadurai",
            "Natham",
            "Batlagundu",
            "Andipatti",
            "Periyakulam",
            "Kariapatti",
            "Srivilliputhur"
        ]
    );

    return Results.Ok(response);
})
.WithName("GetMasterLocations")
.WithTags("MasterData");

api.MapGet("/patients", async (IPatientRepository patientRepository, CancellationToken ct) =>
{
    var patients = await patientRepository.GetAllAsync(ct);
    var dtos = patients
        .Select(p => new PatientDto(
            p.Id, p.PatientCode, p.FullName, p.Phone,
            p.AddressLine1, p.AddressLine2, p.CityOrVillage,
            p.District, p.State, p.Country, p.CreatedAtUtc))
        .ToList();

    return Results.Ok(dtos);
})
.WithName("GetPatients")
.WithTags("Patients");

api.MapPost("/patients", async (
    CreatePatientRequest request,
    IPatientRepository patientRepository,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.AddressLine1))
    {
        return Results.BadRequest(new { error = "AddressLine1 is required." });
    }

    var existing = await patientRepository.GetAllAsync(ct);
    var nextNumber = 1001 + existing.Count;
    var patient = new Patient(
        Id: $"pat-{Guid.NewGuid():N}"[..12],
        PatientCode: $"AEH-MDU-{nextNumber}",
        FullName: string.IsNullOrWhiteSpace(request.FullName) ? $"Patient {nextNumber}" : request.FullName.Trim(),
        Phone: string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
        AddressLine1: request.AddressLine1.Trim(),
        AddressLine2: string.IsNullOrWhiteSpace(request.AddressLine2) ? null : request.AddressLine2.Trim(),
        CityOrVillage: string.IsNullOrWhiteSpace(request.CityOrVillage) ? null : request.CityOrVillage.Trim(),
        District: string.IsNullOrWhiteSpace(request.District) ? "Madurai" : request.District.Trim(),
        State: string.IsNullOrWhiteSpace(request.State) ? "Tamil Nadu" : request.State.Trim(),
        Country: string.IsNullOrWhiteSpace(request.Country) ? "India" : request.Country.Trim(),
        CreatedAtUtc: DateTimeOffset.UtcNow
    );

    var saved = await patientRepository.AddAsync(patient, ct);
    var dto = new PatientDto(
        saved.Id, saved.PatientCode, saved.FullName, saved.Phone,
        saved.AddressLine1, saved.AddressLine2, saved.CityOrVillage,
        saved.District, saved.State, saved.Country, saved.CreatedAtUtc);

    return Results.Created($"/api/patients/{dto.Id}", dto);
})
.WithName("CreatePatient")
.WithTags("Patients");

app.Run();
