using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using ElectricityAggregation.Models;
using Microsoft.Extensions.Logging;

namespace ElectricityAggregation.Services;

public interface ICsvParser
{
    IEnumerable<ElectricityRecord> Parse(Stream csvStream);
}

public class CsvParser : ICsvParser
{
    private readonly ILogger<CsvParser> _logger;

    public CsvParser(ILogger<CsvParser> logger)
    {
        _logger = logger;
    }

    public IEnumerable<ElectricityRecord> Parse(Stream csvStream)
    {
        using var reader = new StreamReader(csvStream);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            Delimiter = ";",
            BadDataFound = null,
            MissingFieldFound = null
        });

        csv.Context.RegisterClassMap<ElectricityRecordMap>();

        while (csv.Read())
        {
            ElectricityRecord? record = null;
            try
            {
                record = csv.GetRecord<CsvRow>()?.ToElectricityRecord();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "bad row at line {Row}", csv.Context.Parser?.Row);
            }

            if (record is not null)
                yield return record;
        }
    }

    private sealed class CsvRow
    {
        public string Tinklas { get; set; } = "";
        public string ObjPavadinimas { get; set; } = "";
        public string PPlus { get; set; } = "";
        public string PMinus { get; set; } = "";
        public string PlT { get; set; } = "";

        public ElectricityRecord? ToElectricityRecord()
        {
            if (string.IsNullOrWhiteSpace(PlT))
                return null;

            if (!DateTime.TryParse(PlT, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return null;

            return new ElectricityRecord
            {
                Region = Tinklas,
                BuildingType = ObjPavadinimas,
                PowerConsumed = ParseDecimal(PPlus),
                PowerProduced = ParseDecimal(PMinus),
                RecordMonth = new YearMonth(dt.Year, dt.Month)
            };
        }

        static decimal ParseDecimal(string value) =>
            decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result) ? result : 0m;
    }

    private sealed class ElectricityRecordMap : ClassMap<CsvRow>
    {
        public ElectricityRecordMap()
        {
            Map(m => m.Tinklas).Name("TINKLAS");
            Map(m => m.ObjPavadinimas).Name("OBJ_PAVADINIMAS");
            Map(m => m.PPlus).Name("P+");
            Map(m => m.PMinus).Name("P-");
            Map(m => m.PlT).Name("PL_T");
        }
    }
}
