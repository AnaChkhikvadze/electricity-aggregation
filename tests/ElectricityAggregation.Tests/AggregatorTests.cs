using ElectricityAggregation.Models;
using ElectricityAggregation.Services;
using FluentAssertions;
using Xunit;

namespace ElectricityAggregation.Tests;

public class AggregatorTests
{
    [Fact]
    public void Groups_by_region_and_month()
    {
        var records = new[]
        {
            new ElectricityRecord { Region = "Vilnius", BuildingType = "Butas", PowerConsumed = 100, PowerProduced = 10, RecordMonth = new YearMonth(2024, 1) },
            new ElectricityRecord { Region = "Vilnius", BuildingType = "Butas", PowerConsumed = 200, PowerProduced = 20, RecordMonth = new YearMonth(2024, 1) },
            new ElectricityRecord { Region = "Kaunas", BuildingType = "Butas", PowerConsumed = 50, PowerProduced = 5, RecordMonth = new YearMonth(2024, 1) },
        };

        var result = new Aggregator().Aggregate(records);

        result.Should().HaveCount(2);
        result.Single(r => r.Region == "Vilnius").TotalPowerConsumed.Should().Be(300);
    }

    [Fact]
    public void Filters_non_apartments()
    {
        var records = new[]
        {
            new ElectricityRecord { Region = "Vilnius", BuildingType = "Butas", PowerConsumed = 100, PowerProduced = 10, RecordMonth = new YearMonth(2024, 1) },
            new ElectricityRecord { Region = "Vilnius", BuildingType = "Namas", PowerConsumed = 500, PowerProduced = 50, RecordMonth = new YearMonth(2024, 1) },
        };

        var result = new Aggregator().Aggregate(records);

        result.Should().HaveCount(1);
        result[0].TotalPowerConsumed.Should().Be(100);
    }
}
