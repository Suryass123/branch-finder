using BranchFinder.Core.Interfaces;
using BranchFinder.Core.Models;
using BranchFinder.Infrastructure.Configuration;
using BranchFinder.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace BranchFinder.Infrastructure.Repositories;

public sealed class GeocodeCacheRepository : IGeocodeCacheRepository
{
    private readonly JsonFileStore<Dictionary<string, GeocodeCacheEntry>> _store;

    public GeocodeCacheRepository(IOptions<DataStorageOptions> options, string contentRootPath)
    {
        var dataDir = Path.IsPathRooted(options.Value.DataDirectory)
            ? options.Value.DataDirectory
            : Path.GetFullPath(Path.Combine(contentRootPath, options.Value.DataDirectory));

        _store = new JsonFileStore<Dictionary<string, GeocodeCacheEntry>>(
            Path.Combine(dataDir, "geocode-cache.json"));
    }

    public async Task<GeocodeCacheEntry?> GetAsync(string normalizedAddress, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(normalizedAddress))
        {
            return null;
        }

        var cache = await _store.ReadAsync(
            () => new Dictionary<string, GeocodeCacheEntry>(StringComparer.OrdinalIgnoreCase),
            cancellationToken);

        return cache.TryGetValue(normalizedAddress, out var entry) ? entry : null;
    }

    public async Task SetAsync(GeocodeCacheEntry entry, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(entry.NormalizedAddress))
        {
            return;
        }

        await _store.UpdateAsync(
            () => new Dictionary<string, GeocodeCacheEntry>(StringComparer.OrdinalIgnoreCase),
            cache =>
            {
                cache[entry.NormalizedAddress] = entry;
                return (cache, true);
            },
            cancellationToken);
    }
}
