using ElectricityAggregation.Models;
using ElectricityAggregation.Services;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace ElectricityAggregation.Tests;

public class CsvCacheServiceTests
{
    private readonly IMemoryCache _cache;
    private readonly IFileDownloader _downloader = Substitute.For<IFileDownloader>();
    private readonly IUrlProvider _urlProvider = Substitute.For<IUrlProvider>();
    private readonly ICsvParser _parser = Substitute.For<ICsvParser>();

    private readonly CsvCacheService _sut;

    public CsvCacheServiceTests()
    {
        _cache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 10 });
        _sut = new CsvCacheService(
            _cache,
            _downloader,
            _urlProvider,
            _parser,
            NullLogger<CsvCacheService>.Instance);
    }

    [Fact]
    public async Task GetOrDownloadAsync_returns_cached_data_on_second_call()
    {
        var month = new YearMonth(2024, 7);
        var url = new Uri("http://example.com/2024-07.csv");
        var stream = new MemoryStream();
        var records = new List<ElectricityRecord>
        {
            new() { Region = "Vilnius", BuildingType = "Butas", PowerConsumed = 50m, PowerProduced = 5m, RecordMonth = month }
        };

        _urlProvider.GetCsvUrl(month).Returns(url);
        _downloader.DownloadAsync(url, Arg.Any<CancellationToken>()).Returns(stream);
        _parser.Parse(Arg.Any<Stream>()).Returns(records);

        var first = await _sut.GetOrDownloadAsync(month, CancellationToken.None);
        var second = await _sut.GetOrDownloadAsync(month, CancellationToken.None);

        first.Should().BeEquivalentTo(records);
        second.Should().BeSameAs(first);

        //downloader should only be called once
        await _downloader.Received(1).DownloadAsync(url, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetOrDownloadAsync_downloads_fresh_after_invalidate()
    {
        var month = new YearMonth(2024, 8);
        var url = new Uri("http://example.com/2024-08.csv");
        var stream = new MemoryStream();
        var records = new List<ElectricityRecord>
        {
            new() { Region = "Kaunas", BuildingType = "Butas", PowerConsumed = 75m, PowerProduced = 7m, RecordMonth = month }
        };

        _urlProvider.GetCsvUrl(month).Returns(url);
        _downloader.DownloadAsync(url, Arg.Any<CancellationToken>()).Returns(stream);
        _parser.Parse(Arg.Any<Stream>()).Returns(records);

        await _sut.GetOrDownloadAsync(month, CancellationToken.None);
        _sut.Invalidate(month);
        await _sut.GetOrDownloadAsync(month, CancellationToken.None);

        await _downloader.Received(2).DownloadAsync(url, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetOrDownloadAsync_handles_empty_result()
    {
        var month = new YearMonth(2024, 9);
        var url = new Uri("http://example.com/2024-09.csv");

        _urlProvider.GetCsvUrl(month).Returns(url);
        _downloader.DownloadAsync(url, Arg.Any<CancellationToken>()).Returns(new MemoryStream());
        _parser.Parse(Arg.Any<Stream>()).Returns(new List<ElectricityRecord>());

        var result = await _sut.GetOrDownloadAsync(month, CancellationToken.None);

        result.Should().BeEmpty();
    }
}
