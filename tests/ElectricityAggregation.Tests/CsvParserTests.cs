using System.Text;
using ElectricityAggregation.Models;
using ElectricityAggregation.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ElectricityAggregation.Tests;

public class CsvParserTests
{
    private readonly CsvParser _parser = new(NullLogger<CsvParser>.Instance);

    [Fact]
    public void Parses_valid_records()
    {
        var csv = """
            TINKLAS;OBJ_PAVADINIMAS;P+;P-;PL_T
            Vilnius;Butas;1000.50;50.25;2024-10-01
            Kaunas;Namas;2000;100;2024-10-15
            """;

        var result = Parse(csv);

        result.Should().HaveCount(2);
        result[0].Region.Should().Be("Vilnius");
        result[0].PowerConsumed.Should().Be(1000.50m);
        result[0].RecordMonth.Should().Be(new YearMonth(2024, 10));
    }

    [Fact]
    public void Skips_rows_without_date()
    {
        var csv = """
            TINKLAS;OBJ_PAVADINIMAS;P+;P-;PL_T
            Vilnius;Butas;100;10;2024-10-01
            Kaunas;Butas;200;20;
            """;

        var result = Parse(csv);
        result.Should().HaveCount(1);
    }

    [Fact]
    public void Handles_empty_power_values()
    {
        var csv = """
            TINKLAS;OBJ_PAVADINIMAS;P+;P-;PL_T
            Vilnius;Butas;;50;2024-10-01
            """;

        var result = Parse(csv);
        result[0].PowerConsumed.Should().Be(0m);
    }

    [Fact]
    public void Handles_malformed_rows_gracefully()
    {
        var csv = """
            TINKLAS;OBJ_PAVADINIMAS;P+;P-;PL_T
            Vilnius;Butas;100;10;2024-10-01
            ;;;malformed;not-a-date
            Kaunas;Namas;200;20;2024-10-15
            """;

        var result = Parse(csv);

        result.Should().HaveCount(2);
        result[0].Region.Should().Be("Vilnius");
        result[1].Region.Should().Be("Kaunas");
    }

    [Fact]
    public void Handles_empty_file()
    {
        var csv = """
            TINKLAS;OBJ_PAVADINIMAS;P+;P-;PL_T
            """;

        var result = Parse(csv);
        result.Should().BeEmpty();
    }

    private List<ElectricityRecord> Parse(string csv)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        return _parser.Parse(stream).ToList();
    }
}
