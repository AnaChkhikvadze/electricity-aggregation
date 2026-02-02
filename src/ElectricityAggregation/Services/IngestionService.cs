using ElectricityAggregation.Data;
using ElectricityAggregation.Models;
using Microsoft.Extensions.Logging;

namespace ElectricityAggregation.Services;

public interface IIngestionService
{
    Task IngestAsync(IEnumerable<YearMonth> months, CancellationToken ct);
}

public class IngestionService : IIngestionService
{
    private readonly ICsvCacheService _csvCache;
    private readonly IAggregator _aggregator;
    private readonly IElectricityRepository _repository;
    private readonly ILogger<IngestionService> _logger;

    public IngestionService(
        ICsvCacheService csvCache,
        IAggregator aggregator,
        IElectricityRepository repository,
        ILogger<IngestionService> logger)
    {
        _csvCache = csvCache;
        _aggregator = aggregator;
        _repository = repository;
        _logger = logger;
    }

    public async Task IngestAsync(IEnumerable<YearMonth> months, CancellationToken ct)
    {
        foreach (var month in months)
        {
            ct.ThrowIfCancellationRequested();
            await ProcessMonth(month, ct);
        }
    }

    private async Task ProcessMonth(YearMonth month, CancellationToken ct)
    {
        _logger.LogInformation("Processing {Month}...", month);

        var records = await _csvCache.GetOrDownloadAsync(month, ct);
        var aggregated = _aggregator.Aggregate(records);

        if (aggregated.Count > 0)
        {
            await _repository.UpsertAsync(aggregated, ct);
            _logger.LogInformation("saved {Count} records for {Month}", aggregated.Count, month);
        }
        else
        {
            _logger.LogWarning("no apartment data in {Month}", month);
        }
    }
}
