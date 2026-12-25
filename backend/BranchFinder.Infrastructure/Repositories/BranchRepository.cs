using System.Globalization;
using System.Text.RegularExpressions;
using BranchFinder.Core.Interfaces;
using BranchFinder.Core.Models;
using BranchFinder.Infrastructure.Configuration;
using BranchFinder.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace BranchFinder.Infrastructure.Repositories;

public sealed partial class BranchRepository : IBranchRepository
{
    private static readonly HashSet<string> BaseHospitalNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Madurai", "Tirunelveli", "Coimbatore", "Pondicherry", "Salem",
        "Chennai", "Thirupathi", "Tiruppur", "Thoothukkudi", "Udumalpet",
        "Dindigul", "Theni"
    };

    private static readonly HashSet<string> PuducherryBranches = new(StringComparer.OrdinalIgnoreCase)
    {
        "Pondicherry", "Chinnakadai", "Thirukanoor"
    };

    private readonly JsonFileStore<List<Branch>> _store;
    private readonly string _seedCsvPath;

    public BranchRepository(IOptions<DataStorageOptions> options, string contentRootPath)
    {
        var dataDir = ResolvePath(contentRootPath, options.Value.DataDirectory);
        _seedCsvPath = ResolvePath(contentRootPath, options.Value.SeedBranchesCsvPath);
        _store = new JsonFileStore<List<Branch>>(Path.Combine(dataDir, "branches.json"));
    }

    public async Task<IReadOnlyList<Branch>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var branches = await _store.ReadAsync(() => LoadFromSeedCsv(_seedCsvPath), cancellationToken);
        return branches;
    }

    private static List<Branch> LoadFromSeedCsv(string csvPath)
    {
        if (!File.Exists(csvPath))
        {
            return [];
        }

        var lines = File.ReadAllLines(csvPath);
        var result = new List<Branch>();
        var index = 1;

        foreach (var rawLine in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                continue;
            }

            var parts = rawLine.Split(',');
            if (parts.Length < 3)
            {
                continue;
            }

            var name = parts[0].Trim();
            if (!double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
                !double.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
            {
                continue;
            }

            var slug = NonAlnumRegex().Replace(name.ToLowerInvariant(), "-").Trim('-');
            var id = $"{slug}-{index}";
            var type = BaseHospitalNames.Contains(name)
                ? BranchTypeValues.BaseHospital
                : string.Equals(name, "Madurai City Center", StringComparison.OrdinalIgnoreCase)
                    ? BranchTypeValues.CityCenter
                    : BranchTypeValues.VisionCenter;

            var state = string.Equals(name, "Thirupathi", StringComparison.OrdinalIgnoreCase)
                ? "Andhra Pradesh"
                : PuducherryBranches.Contains(name)
                    ? "Puducherry"
                    : "Tamil Nadu";

            var isValid = lat is >= 6.0 and <= 22.0 && lng is >= 72.0 and <= 85.0;
            var note = isValid
                ? null
                : $"Coordinates ({lat}, {lng}) appear outside South India; excluded from nearest-branch ranking.";

            result.Add(new Branch(id, name, type, lat, lng, null, state, isValid, note));
            index++;
        }

        return result;
    }

    private static string ResolvePath(string contentRootPath, string path)
        => Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(contentRootPath, path));

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlnumRegex();
}
