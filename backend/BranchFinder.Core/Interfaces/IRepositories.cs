using BranchFinder.Core.Models;

namespace BranchFinder.Core.Interfaces;

public interface IBranchRepository
{
    Task<IReadOnlyList<Branch>> GetAllAsync(CancellationToken cancellationToken = default);
}

public interface IPatientRepository
{
    Task<IReadOnlyList<Patient>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Patient?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<Patient> AddAsync(Patient patient, CancellationToken cancellationToken = default);
}

public interface IGeocodeCacheRepository
{
    Task<GeocodeCacheEntry?> GetAsync(string normalizedAddress, CancellationToken cancellationToken = default);
    Task SetAsync(GeocodeCacheEntry entry, CancellationToken cancellationToken = default);
}
