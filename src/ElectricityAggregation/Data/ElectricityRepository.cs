using System.Text;
using Dapper;
using ElectricityAggregation.Models;
using Npgsql;

namespace ElectricityAggregation.Data;

public interface IElectricityRepository
{
    Task UpsertAsync(IEnumerable<AggregatedElectricityUsage> data, CancellationToken ct);
    Task<List<AggregatedElectricityUsage>> GetAsync(string? region, YearMonth? month, YearMonth? startMonth, YearMonth? endMonth, CancellationToken ct);
}

public class ElectricityRepository : IElectricityRepository
{
    private readonly string _connectionString;

    public ElectricityRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task UpsertAsync(IEnumerable<AggregatedElectricityUsage> data, CancellationToken ct)
    {
        var list = data.ToList();
        if (list.Count == 0) return;

        const string sql = """
            INSERT INTO aggregated_electricity (region, month, total_power_consumed, total_power_produced)
            VALUES (@Region, @Month, @TotalPowerConsumed, @TotalPowerProduced)
            ON CONFLICT (region, month) DO UPDATE SET
                total_power_consumed = EXCLUDED.total_power_consumed,
                total_power_produced = EXCLUDED.total_power_produced
            """;

        var parameters = list.Select(a => new
        {
            a.Region,
            Month = a.Month.ToDateTime(),
            a.TotalPowerConsumed,
            a.TotalPowerProduced
        });

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        await conn.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: ct));
    }

    public async Task<List<AggregatedElectricityUsage>> GetAsync(
        string? region, YearMonth? month, YearMonth? startMonth, YearMonth? endMonth, CancellationToken ct)
    {
        var sql = new StringBuilder("""
            SELECT region, month, total_power_consumed, total_power_produced
            FROM aggregated_electricity WHERE 1=1
            """);

        var p = new DynamicParameters();

        if (!string.IsNullOrWhiteSpace(region))
        {
            sql.AppendLine(" AND LOWER(region) = LOWER(@Region)");
            p.Add("Region", region);
        }
        if (month.HasValue)
        {
            sql.AppendLine(" AND month = @Month");
            p.Add("Month", month.Value.ToDateTime());
        }
        if (startMonth.HasValue)
        {
            sql.AppendLine(" AND month >= @Start");
            p.Add("Start", startMonth.Value.ToDateTime());
        }
        if (endMonth.HasValue)
        {
            sql.AppendLine(" AND month <= @End");
            p.Add("End", endMonth.Value.ToDateTime());
        }

        sql.AppendLine(" ORDER BY month DESC, region");

        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync(ct);

        var rows = await conn.QueryAsync<DbRow>(new CommandDefinition(sql.ToString(), p, cancellationToken: ct));

        return rows.Select(r => new AggregatedElectricityUsage
        {
            Region = r.region,
            Month = new YearMonth(r.month.Year, r.month.Month),
            TotalPowerConsumed = r.total_power_consumed,
            TotalPowerProduced = r.total_power_produced
        }).ToList();
    }

    private record DbRow(string region, DateTime month, decimal total_power_consumed, decimal total_power_produced);
}
