using System.Text.Json;

namespace BranchFinder.Infrastructure.Persistence;

public sealed class JsonFileStore<T>
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public JsonFileStore(string filePath)
    {
        _filePath = filePath;
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    public string FilePath => _filePath;

    public async Task<T> ReadAsync(Func<T> defaultFactory, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            return await ReadUnsafeAsync(defaultFactory, cancellationToken);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<TResult> UpdateAsync<TResult>(
        Func<T> defaultFactory,
        Func<T, (T Updated, TResult Result)> mutator,
        CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var current = await ReadUnsafeAsync(defaultFactory, cancellationToken);
            var (updated, result) = mutator(current);
            await WriteUnsafeAsync(updated, cancellationToken);
            return result;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task WriteAsync(T value, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            await WriteUnsafeAsync(value, cancellationToken);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<T> ReadUnsafeAsync(Func<T> defaultFactory, CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            var fallback = defaultFactory();
            await WriteUnsafeAsync(fallback, cancellationToken);
            return fallback;
        }

        var json = await File.ReadAllTextAsync(_filePath, cancellationToken);
        if (string.IsNullOrWhiteSpace(json))
        {
            var fallback = defaultFactory();
            await WriteUnsafeAsync(fallback, cancellationToken);
            return fallback;
        }

        return JsonSerializer.Deserialize<T>(json, _jsonOptions) ?? defaultFactory();
    }

    private async Task WriteUnsafeAsync(T value, CancellationToken cancellationToken)
    {
        var tempPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(value, _jsonOptions);
        await File.WriteAllTextAsync(tempPath, json, cancellationToken);
        File.Move(tempPath, _filePath, overwrite: true);
    }
}
