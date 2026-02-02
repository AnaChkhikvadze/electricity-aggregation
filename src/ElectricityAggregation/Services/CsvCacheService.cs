using ElectricityAggregation.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace ElectricityAggregation.Services;

public interface ICsvCacheService
{
    Task<List<ElectricityRecord>> GetOrDownloadAsync(YearMonth month, CancellationToken ct);
    void Invalidate(YearMonth month);
    void Clear();
}

public class CsvCacheService : ICsvCacheService
{
    private readonly IMemoryCache _cache;
    private readonly IFileDownloader _downloader;
    private readonly IUrlProvider _urlProvider;
    private readonly ICsvParser _parser;
    private readonly ILogger<CsvCacheService> _logger;
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromHours(2);

    public CsvCacheService(
        IMemoryCache cache,
        IFileDownloader downloader,
        IUrlProvider urlProvider,
        ICsvParser parser,
        ILogger<CsvCacheService> logger)
    {
        _cache = cache;
        _downloader = downloader;
        _urlProvider = urlProvider;
        _parser = parser;
        _logger = logger;
    }

    public async Task<List<ElectricityRecord>> GetOrDownloadAsync(YearMonth month, CancellationToken ct)
    {
        var cacheKey = BuildCacheKey(month);

        if (_cache.TryGetValue(cacheKey, out List<ElectricityRecord>? cached) && cached is not null)
        {
            _logger.LogDebug("Cache hit for {Month}", month);
            return cached;
        }

        _logger.LogDebug("Cache miss for {Month}, downloading...", month);
        var records = await DownloadAndParseAsync(month, ct);

        var options = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(_cacheExpiration)
            .SetSize(records.Count);

        _cache.Set(cacheKey, records, options);
        _logger.LogInformation("Cached {Count} records for {Month}", records.Count, month);

        return records;
    }

    public void Invalidate(YearMonth month)
    {
        var key = BuildCacheKey(month);
        _cache.Remove(key);
        _logger.LogDebug("Invalidated cache for {Month}", month);
    }

    public void Clear()
    {
        //IMemoryCache doesn't support clearing all keys directly
        _logger.LogWarning("clear called but IMemoryCache doesn't support full clear");
    }

    private async Task<List<ElectricityRecord>> DownloadAndParseAsync(YearMonth month, CancellationToken ct)
    {
        var url = _urlProvider.GetCsvUrl(month);
        await using var stream = await _downloader.DownloadAsync(url, ct);

        //materialize to list since we're caching it
        return _parser.Parse(stream).ToList();
    }

    private static string BuildCacheKey(YearMonth month) => $"csv:{month}";
}
