using ElectricityAggregation.Data;
using ElectricityAggregation.Models;
using FluentAssertions;
using Testcontainers.PostgreSql;
using Xunit;

namespace ElectricityAggregation.Tests;

public class IntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    private ElectricityRepository _repo = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        DbMigrator.Migrate(_postgres.GetConnectionString());
        _repo = new ElectricityRepository(_postgres.GetConnectionString());
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task Can_upsert_and_retrieve_data()
    {
        var data = new[]
        {
            new AggregatedElectricityUsage { Region = "Vilnius", Month = new YearMonth(2024, 10), TotalPowerConsumed = 1000, TotalPowerProduced = 100 },
            new AggregatedElectricityUsage { Region = "Kaunas", Month = new YearMonth(2024, 10), TotalPowerConsumed = 2000, TotalPowerProduced = 200 },
        };

        await _repo.UpsertAsync(data, CancellationToken.None);

        var result = await _repo.GetAsync(null, null, null, null, CancellationToken.None);
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task Upsert_updates_existing()
    {
        var initial = new AggregatedElectricityUsage { Region = "Test", Month = new YearMonth(2024, 11), TotalPowerConsumed = 100, TotalPowerProduced = 10 };
        await _repo.UpsertAsync(new[] { initial }, CancellationToken.None);

        var updated = new AggregatedElectricityUsage { Region = "Test", Month = new YearMonth(2024, 11), TotalPowerConsumed = 999, TotalPowerProduced = 99 };
        await _repo.UpsertAsync(new[] { updated }, CancellationToken.None);

        var result = await _repo.GetAsync("Test", null, null, null, CancellationToken.None);
        result.Should().HaveCount(1);
        result[0].TotalPowerConsumed.Should().Be(999);
    }

    [Fact]
    public async Task Filters_by_region()
    {
        var data = new[]
        {
            new AggregatedElectricityUsage { Region = "Vilnius", Month = new YearMonth(2024, 12), TotalPowerConsumed = 100, TotalPowerProduced = 10 },
            new AggregatedElectricityUsage { Region = "Kaunas", Month = new YearMonth(2024, 12), TotalPowerConsumed = 200, TotalPowerProduced = 20 },
        };
        await _repo.UpsertAsync(data, CancellationToken.None);

        var result = await _repo.GetAsync("Vilnius", null, null, null, CancellationToken.None);
        result.Should().HaveCount(1);
        result[0].Region.Should().Be("Vilnius");
    }
}
