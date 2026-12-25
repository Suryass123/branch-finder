using BranchFinder.Core.Interfaces;
using BranchFinder.Core.Models;
using BranchFinder.Infrastructure.Configuration;
using BranchFinder.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace BranchFinder.Infrastructure.Repositories;

public sealed class PatientRepository : IPatientRepository
{
    private readonly JsonFileStore<List<Patient>> _store;

    public PatientRepository(IOptions<DataStorageOptions> options, string contentRootPath)
    {
        var dataDir = Path.IsPathRooted(options.Value.DataDirectory)
            ? options.Value.DataDirectory
            : Path.GetFullPath(Path.Combine(contentRootPath, options.Value.DataDirectory));

        _store = new JsonFileStore<List<Patient>>(Path.Combine(dataDir, "patients.json"));
    }

    public async Task<IReadOnlyList<Patient>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var patients = await _store.ReadAsync(() => [], cancellationToken);
        return patients.OrderByDescending(p => p.CreatedAtUtc).ToList();
    }

    public async Task<Patient?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var patients = await _store.ReadAsync(() => [], cancellationToken);
        return patients.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<Patient> AddAsync(Patient patient, CancellationToken cancellationToken = default)
    {
        return await _store.UpdateAsync(
            () => [],
            patients =>
            {
                patients.Add(patient);
                return (patients, patient);
            },
            cancellationToken);
    }
}
