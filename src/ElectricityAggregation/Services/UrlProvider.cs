using ElectricityAggregation.Models;
using Microsoft.Extensions.Options;

namespace ElectricityAggregation.Services;

public interface IUrlProvider
{
    IReadOnlyList<YearMonth> GetAvailableMonths();
    Uri GetCsvUrl(YearMonth month);
}

public class UrlProvider : IUrlProvider
{
    private readonly ElectricityDataOptions _options;

    public UrlProvider(IOptions<ElectricityDataOptions> options)
    {
        _options = options.Value;
    }

    public IReadOnlyList<YearMonth> GetAvailableMonths()
    {
        var result = new List<YearMonth>();
        foreach (var key in _options.MonthlyUrls.Keys)
        {
            if (YearMonth.TryParse(key, out var month))
                result.Add(month);
        }
        return result.OrderByDescending(m => m).ToList();
    }

    // TODO: fetch available months from data.gov.lt API instead of hardcoded config
    public Uri GetCsvUrl(YearMonth month)
    {
        var key = month.ToString();
        if (_options.MonthlyUrls.TryGetValue(key, out var url))
            return new Uri(url);

        throw new InvalidOperationException($"No URL for {key} - check ElectricityData:MonthlyUrls config");
    }
}

public class ElectricityDataOptions
{
    public const string SectionName = "ElectricityData";
    public Dictionary<string, string> MonthlyUrls { get; set; } = new();
}
