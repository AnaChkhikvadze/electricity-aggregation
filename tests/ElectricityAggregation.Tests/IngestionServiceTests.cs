using ElectricityAggregation.Data;
using ElectricityAggregation.Models;
using ElectricityAggregation.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace ElectricityAggregation.Tests;

public class IngestionServiceTests
{
    private readonly ICsvCacheService _csvCache = Substitute.For<ICsvCacheService>();
    private readonly IAggregator _aggregator = Substitute.For<IAggregator>();
    private readonly IElectricityRepository _repository = Substitute.For<IElectricityRepository>();

    private readonly IngestionService _sut;

    public IngestionServiceTests()
    {
        _sut = new IngestionService(
            _csvCache,
            _aggregator,
            _repository,
            NullLogger<IngestionService>.Instance);
    }

    [Fact]
    public async Task IngestAsync_downloads_parses_aggregates_and_saves()
    {
        var month = new YearMonth(2024, 10);
        var records = new List<ElectricityRecord>
        {
            new() { Region = "Vilnius", BuildingType = "Butas", PowerConsumed = 100, PowerProduced = 10, RecordMonth = month }
        };
        var aggregated = new List<AggregatedElectricityUsage>
        {
            new() { Region = "Vilnius", Month = month, TotalPowerConsumed = 100, TotalPowerProduced = 10 }
        };

        _csvCache.GetOrDownloadAsync(month, Arg.Any<CancellationToken>()).Returns(records);
        _aggregator.Aggregate(records).Returns(aggregated);

        await _sut.IngestAsync(new[] { month }, CancellationToken.None);

        await _repository.Received(1).UpsertAsync(aggregated, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task IngestAsync_skips_save_when_no_apartment_data()
    {
        var month = new YearMonth(2024, 10);

        _csvCache.GetOrDownloadAsync(month, Arg.Any<CancellationToken>()).Returns(new List<ElectricityRecord>());
        _aggregator.Aggregate(Arg.Any<IEnumerable<ElectricityRecord>>())
            .Returns(new List<AggregatedElectricityUsage>());

        await _sut.IngestAsync(new[] { month }, CancellationToken.None);

        await _repository.DidNotReceive().UpsertAsync(Arg.Any<IEnumerable<AggregatedElectricityUsage>>(), Arg.Any<CancellationToken>());
    }
}
