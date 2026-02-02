namespace ElectricityAggregation.Models;

public record ElectricityRecord
{
    public required string Region { get; init; }
    public required string BuildingType { get; init; }
    public required decimal PowerConsumed { get; init; }
    public required decimal PowerProduced { get; init; }
    public required YearMonth RecordMonth { get; init; }
}

public record AggregatedElectricityUsage
{
    public required string Region { get; init; }
    public required YearMonth Month { get; init; }
    public required decimal TotalPowerConsumed { get; init; }
    public required decimal TotalPowerProduced { get; init; }
}

public readonly record struct YearMonth : IComparable<YearMonth>
{
    public int Year { get; }
    public int Month { get; }

    public YearMonth(int year, int month)
    {
        Year = year;
        Month = month;
    }

    public DateTime ToDateTime() => new(Year, Month, 1);

    public static bool TryParse(string? value, out YearMonth result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var parts = value.Split('-');
        if (parts.Length != 2)
            return false;

        if (!int.TryParse(parts[0], out var year) || !int.TryParse(parts[1], out var month))
            return false;

        result = new YearMonth(year, month);
        return true;
    }

    public int CompareTo(YearMonth other)
    {
        var yearComparison = Year.CompareTo(other.Year);
        return yearComparison != 0 ? yearComparison : Month.CompareTo(other.Month);
    }

    public override string ToString() => $"{Year:D4}-{Month:D2}";
}
