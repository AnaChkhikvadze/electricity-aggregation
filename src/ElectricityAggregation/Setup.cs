using ElectricityAggregation.Data;
using ElectricityAggregation.Services;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Extensions.Http;

namespace ElectricityAggregation;

public static class Setup
{
    public static IServiceCollection AddElectricityServices(this IServiceCollection services, string connectionString)
    {
        services.AddMemoryCache(opts =>
        {
            opts.SizeLimit = 50; //max ~50 months worth of data
        });

        services.AddSingleton<IElectricityRepository>(new ElectricityRepository(connectionString));
        services.AddSingleton<IUrlProvider, UrlProvider>();
        services.AddSingleton<ICsvParser, CsvParser>();
        services.AddSingleton<IAggregator, Aggregator>();
        services.AddSingleton<ICsvCacheService, CsvCacheService>();
        services.AddSingleton<IIngestionService, IngestionService>();

        services.AddHttpClient<IFileDownloader, FileDownloader>()
            .AddPolicyHandler(GetRetryPolicy());

        return services;
    }

    public static void RunMigrations(string connectionString)
    {
        DbMigrator.Migrate(connectionString);
    }

    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .WaitAndRetryAsync(3, retry => TimeSpan.FromSeconds(Math.Pow(2, retry)));
    }
}
