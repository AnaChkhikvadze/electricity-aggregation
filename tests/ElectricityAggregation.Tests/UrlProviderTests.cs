using ElectricityAggregation.Models;
using ElectricityAggregation.Services;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ElectricityAggregation.Tests;

public class UrlProviderTests
{
    [Fact]
    public void GetAvailableMonths_returns_months_ordered_descending()
    {
        var options = Options.Create(new ElectricityDataOptions
        {
            MonthlyUrls = new Dictionary<string, string>
            {
                ["2024-07"] = "http://example.com/07.csv",
                ["2024-10"] = "http://example.com/10.csv",
                ["2024-08"] = "http://example.com/08.csv",
            }
        });

        var provider = new UrlProvider(options);
        var months = provider.GetAvailableMonths();

        months.Should().HaveCount(3);
        months[0].Should().Be(new YearMonth(2024, 10));
        months[1].Should().Be(new YearMonth(2024, 8));
        months[2].Should().Be(new YearMonth(2024, 7));
    }

    [Fact]
    public void GetCsvUrl_returns_configured_url()
    {
        var options = Options.Create(new ElectricityDataOptions
        {
            MonthlyUrls = new Dictionary<string, string>
            {
                ["2024-10"] = "http://example.com/2024-10.csv"
            }
        });

        var provider = new UrlProvider(options);
        var url = provider.GetCsvUrl(new YearMonth(2024, 10));

        url.Should().Be(new Uri("http://example.com/2024-10.csv"));
    }

    [Fact]
    public void GetCsvUrl_throws_for_unconfigured_month()
    {
        var options = Options.Create(new ElectricityDataOptions
        {
            MonthlyUrls = new Dictionary<string, string>()
        });

        var provider = new UrlProvider(options);

        var act = () => provider.GetCsvUrl(new YearMonth(2024, 10));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*No URL for 2024-10*");
    }
}
