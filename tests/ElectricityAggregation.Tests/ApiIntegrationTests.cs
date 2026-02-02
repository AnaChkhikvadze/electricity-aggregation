using System.Net;
using System.Net.Http.Json;
using ElectricityAggregation.Data;
using ElectricityAggregation.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace ElectricityAggregation.Tests;

public class ApiIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var connStr = _postgres.GetConnectionString();
        DbMigrator.Migrate(connStr);

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IElectricityRepository));
                    if (descriptor != null)
                        services.Remove(descriptor);

                    services.AddSingleton<IElectricityRepository>(new ElectricityRepository(connStr));
                });
            });

        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task GetAggregated_returns_empty_when_no_data()
    {
        var response = await _client.GetAsync("/api/electricity/aggregated");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var data = await response.Content.ReadFromJsonAsync<List<AggregatedResponse>>();
        data.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAggregated_returns_stored_data()
    {
        //seed data
        var repo = new ElectricityRepository(_postgres.GetConnectionString());
        await repo.UpsertAsync(new[]
        {
            new AggregatedElectricityUsage { Region = "Vilnius", Month = new YearMonth(2024, 10), TotalPowerConsumed = 1000, TotalPowerProduced = 100 }
        }, CancellationToken.None);

        var response = await _client.GetAsync("/api/electricity/aggregated");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var data = await response.Content.ReadFromJsonAsync<List<AggregatedResponse>>();
        data.Should().HaveCount(1);
        data![0].Region.Should().Be("Vilnius");
        data[0].TotalConsumed.Should().Be(1000);
    }

    [Fact]
    public async Task GetAggregated_filters_by_region()
    {
        var repo = new ElectricityRepository(_postgres.GetConnectionString());
        await repo.UpsertAsync(new[]
        {
            new AggregatedElectricityUsage { Region = "Vilnius", Month = new YearMonth(2024, 10), TotalPowerConsumed = 100, TotalPowerProduced = 10 },
            new AggregatedElectricityUsage { Region = "Kaunas", Month = new YearMonth(2024, 10), TotalPowerConsumed = 200, TotalPowerProduced = 20 }
        }, CancellationToken.None);

        var response = await _client.GetAsync("/api/electricity/aggregated?region=Vilnius");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var data = await response.Content.ReadFromJsonAsync<List<AggregatedResponse>>();
        data.Should().HaveCount(1);
        data![0].Region.Should().Be("Vilnius");
    }

    [Fact]
    public async Task GetAggregated_returns_bad_request_for_invalid_month()
    {
        var response = await _client.GetAsync("/api/electricity/aggregated?month=invalid");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Health_endpoint_returns_healthy()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private record AggregatedResponse(string Region, string Month, decimal TotalConsumed, decimal TotalProduced);
}
