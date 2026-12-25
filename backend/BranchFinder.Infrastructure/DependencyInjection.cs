using BranchFinder.Core.Interfaces;
using BranchFinder.Infrastructure.Configuration;
using BranchFinder.Infrastructure.Geocoding;
using BranchFinder.Infrastructure.Repositories;
using BranchFinder.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BranchFinder.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string contentRootPath)
    {
        services.Configure<GoogleMapsOptions>(configuration.GetSection(GoogleMapsOptions.SectionName));
        services.Configure<DataStorageOptions>(configuration.GetSection(DataStorageOptions.SectionName));

        services.AddSingleton<IBranchRepository>(sp =>
            new BranchRepository(sp.GetRequiredService<IOptions<DataStorageOptions>>(), contentRootPath));
        services.AddSingleton<IPatientRepository>(sp =>
            new PatientRepository(sp.GetRequiredService<IOptions<DataStorageOptions>>(), contentRootPath));
        services.AddSingleton<IGeocodeCacheRepository>(sp =>
            new GeocodeCacheRepository(sp.GetRequiredService<IOptions<DataStorageOptions>>(), contentRootPath));

        services.AddHttpClient<IGeocodingService, GoogleMapsGeocodingService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddScoped<INearestBranchService, NearestBranchService>();

        return services;
    }
}
