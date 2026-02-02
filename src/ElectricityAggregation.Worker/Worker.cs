using ElectricityAggregation.Services;
using Microsoft.Extensions.Options;

namespace ElectricityAggregation.Worker;

public class Worker : BackgroundService
{
    private readonly IIngestionService _ingestion;
    private readonly IUrlProvider _urlProvider;
    private readonly WorkerOptions _options;
    private readonly ILogger<Worker> _logger;

    public Worker(
        IIngestionService ingestion,
        IUrlProvider urlProvider,
        IOptions<WorkerOptions> options,
        ILogger<Worker> logger)
    {
        _ingestion = ingestion;
        _urlProvider = urlProvider;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Worker started, will run every {Interval}", _options.Interval);

        //run immediately on startup,then periodically
        while (!stoppingToken.IsCancellationRequested)
        {
            await RunIngestionAsync(stoppingToken);

            _logger.LogInformation("Next run in {Interval}", _options.Interval);

            try
            {
                await Task.Delay(_options.Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Worker stopped");
    }

    private async Task RunIngestionAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting electricity data ingestion");

        var months = _urlProvider.GetAvailableMonths();
        if (months.Count == 0)
        {
            _logger.LogWarning("no months configured - nothing to do.");
            return;
        }

        var toProcess = months.Take(_options.MonthsToProcess).ToList();
        _logger.LogInformation("Processing {Count} months: {Months}", toProcess.Count, string.Join(", ", toProcess));

        foreach (var month in toProcess)
        {
            if (stoppingToken.IsCancellationRequested)
                break;

            try
            {
                await _ingestion.IngestAsync(new[] { month }, stoppingToken);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "failed to download CSV for {Month}, continuing with next month", month);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ingestion failed for {Month}, continuing with next month", month);
            }
        }

        _logger.LogInformation("Ingestion cycle completed");
    }
}

public class WorkerOptions
{
    public const string SectionName = "Worker";
    public int MonthsToProcess { get; set; } = 4;
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(6);
}
