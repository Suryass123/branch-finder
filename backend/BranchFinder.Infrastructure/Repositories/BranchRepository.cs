using System.Globalization;
using System.Text;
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
    private readonly string _branchesJsonPath;

    public BranchRepository(IOptions<DataStorageOptions> options, string contentRootPath)
    {
        var dataDir = ResolvePath(contentRootPath, options.Value.DataDirectory);
        _seedCsvPath = ResolvePath(contentRootPath, options.Value.SeedBranchesCsvPath);
        _branchesJsonPath = Path.Combine(dataDir, "branches.json");
        _store = new JsonFileStore<List<Branch>>(_branchesJsonPath);
    }

    public async Task<IReadOnlyList<Branch>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        if (ShouldReloadFromSeedCsv())
        {
            var seeded = LoadFromSeedCsv(_seedCsvPath);
            if (seeded.Count > 0)
            {
                await _store.WriteAsync(seeded, cancellationToken);
                return seeded;
            }
        }

        var branches = await _store.ReadAsync(() => LoadFromSeedCsv(_seedCsvPath), cancellationToken);
        if (branches.Count > 0 && branches.All(b => string.IsNullOrWhiteSpace(b.Address)) && File.Exists(_seedCsvPath))
        {
            var refreshed = LoadFromSeedCsv(_seedCsvPath);
            if (refreshed.Any(b => !string.IsNullOrWhiteSpace(b.Address)))
            {
                await _store.WriteAsync(refreshed, cancellationToken);
                return refreshed;
            }
        }

        return branches;
    }

    private bool ShouldReloadFromSeedCsv()
    {
        if (!File.Exists(_seedCsvPath))
        {
            return false;
        }

        if (!File.Exists(_branchesJsonPath))
        {
            return true;
        }

        return File.GetLastWriteTimeUtc(_seedCsvPath) > File.GetLastWriteTimeUtc(_branchesJsonPath);
    }

    private static List<Branch> LoadFromSeedCsv(string csvPath)
    {
        if (!File.Exists(csvPath))
        {
            return [];
        }

        var lines = File.ReadAllLines(csvPath, Encoding.UTF8);
        if (lines.Length == 0)
        {
            return [];
        }

        var headers = ParseCsvLine(lines[0]);
        var nameIndex = FindColumnIndex(headers, "Branch Name", 0);
        var latIndex = FindColumnIndex(headers, "Latitude", 1);
        var lngIndex = FindColumnIndex(headers, "Longitude", 2);
        var typeIndex = FindColumnIndex(headers, "Centre Type", 3);
        var addressIndex = FindColumnIndex(headers, "Address", 4);

        var result = new List<Branch>();
        var index = 1;

        foreach (var rawLine in lines.Skip(1))
        {
            if (string.IsNullOrWhiteSpace(rawLine))
            {
                continue;
            }

            var parts = ParseCsvLine(rawLine);
            if (parts.Count <= Math.Max(nameIndex, Math.Max(latIndex, lngIndex)))
            {
                continue;
            }

            var name = parts[nameIndex].Trim();
            if (!double.TryParse(parts[latIndex].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
                !double.TryParse(parts[lngIndex].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lng))
            {
                continue;
            }

            var rawType = typeIndex >= 0 && typeIndex < parts.Count ? parts[typeIndex].Trim() : string.Empty;
            var rawAddress = addressIndex >= 0 && addressIndex < parts.Count ? parts[addressIndex].Trim() : string.Empty;
            var address = string.IsNullOrWhiteSpace(rawAddress) ? null : rawAddress;

            var slug = NonAlnumRegex().Replace(name.ToLowerInvariant(), "-").Trim('-');
            var id = $"{slug}-{index}";
            var type = !string.IsNullOrWhiteSpace(rawType)
                ? NormalizeCentreType(rawType)
                : BaseHospitalNames.Contains(name)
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

            result.Add(new Branch(id, name, type, lat, lng, null, state, isValid, note, address));
            index++;
        }

        return result;
    }

    private static int FindColumnIndex(List<string> headers, string columnName, int fallbackIndex)
    {
        for (var i = 0; i < headers.Count; i++)
        {
            if (string.Equals(headers[i].Trim(), columnName, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return fallbackIndex;
    }

    private static string NormalizeCentreType(string value)
    {
        return value.Trim().ToLowerInvariant() switch
        {
            "tertiary centres" or "tertiary centers" => "Tertiary Centres",
            "secondary and surgery centre" or "secondary and surgery center" => "Secondary and Surgery Centre",
            "community center" or "community centre" => "Community Center",
            "vision centre" or "vision center" => "Vision Centre",
            _ => value.Trim()
        };
    }

    private static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(ch);
                }
            }
            else if (ch == '"')
            {
                inQuotes = true;
            }
            else if (ch == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        fields.Add(current.ToString());
        return fields;
    }

    private static string ResolvePath(string contentRootPath, string path)
        => Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(contentRootPath, path));

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlnumRegex();
}
