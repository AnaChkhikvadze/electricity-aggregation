using ElectricityAggregation;
using ElectricityAggregation.Api.Middleware;
using ElectricityAggregation.Data;
using ElectricityAggregation.Models;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "ElectricityAggregation.Api")
        .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"));

    var connStr = builder.Configuration.GetConnectionString("PostgresSQL")
        ?? throw new InvalidOperationException("Connection string required");

    builder.Services.AddElectricityServices(connStr);
    builder.Services.AddHealthChecks().AddNpgSql(connStr);

    var app = builder.Build();

    app.UseMiddleware<ExceptionMiddleware>();
    app.UseSerilogRequestLogging(opts =>
    {
        opts.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
            diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.FirstOrDefault());
        };
    });

    app.MapHealthChecks("/health");

app.MapGet("/api/electricity/aggregated", async (
    string? region,
    string? month,
    string? startMonth,
    string? endMonth,
    IElectricityRepository repo,
    CancellationToken ct) =>
{
    if (month is not null && (startMonth is not null || endMonth is not null))
        return Results.BadRequest(new { error = "Cannot combine 'month' with 'startMonth' or 'endMonth'" });

    YearMonth? m = null, sm = null, em = null;

    if (month is not null)
    {
        if (!YearMonth.TryParse(month, out var parsed))
            return Results.BadRequest(new { error = "Invalid month format, use YYYY-MM" });
        m = parsed;
    }

    if (startMonth is not null)
    {
        if (!YearMonth.TryParse(startMonth, out var parsed))
            return Results.BadRequest(new { error = "Invalid startMonth format" });
        sm = parsed;
    }

    if (endMonth is not null)
    {
        if (!YearMonth.TryParse(endMonth, out var parsed))
            return Results.BadRequest(new { error = "Invalid endMonth format" });
        em = parsed;
    }

    if (sm.HasValue && em.HasValue && sm.Value.CompareTo(em.Value) > 0)
        return Results.BadRequest(new { error = "startMonth must be <= endMonth" });

    var data = await repo.GetAsync(region, m, sm, em, ct);

    return Results.Ok(data.Select(d => new
    {
        d.Region,
        Month = d.Month.ToString(),
        TotalConsumed = d.TotalPowerConsumed,
        TotalProduced = d.TotalPowerProduced
    }));
});

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }
