using ElectricityAggregation.Models;

namespace ElectricityAggregation.Services;

public interface IAggregator
{
    List<AggregatedElectricityUsage> Aggregate(IEnumerable<ElectricityRecord> records);
}

public class Aggregator : IAggregator
{
    public List<AggregatedElectricityUsage> Aggregate(IEnumerable<ElectricityRecord> records)
    {
        var dict = new Dictionary<(string Region, YearMonth Month), (decimal consumed, decimal produced)>();

        foreach (var r in records)
        {
            if (!string.Equals(r.BuildingType?.Trim(), "Butas", StringComparison.OrdinalIgnoreCase))
                continue;

            var key = (r.Region, r.RecordMonth);
            if (!dict.TryGetValue(key, out var acc))
                acc = (0, 0);

            dict[key] = (acc.consumed + r.PowerConsumed, acc.produced + r.PowerProduced);
        }

        return dict.Select(kvp => new AggregatedElectricityUsage
        {
            Region = kvp.Key.Region,
            Month = kvp.Key.Month,
            TotalPowerConsumed = kvp.Value.consumed,
            TotalPowerProduced = kvp.Value.produced
        }).ToList();
    }
}
