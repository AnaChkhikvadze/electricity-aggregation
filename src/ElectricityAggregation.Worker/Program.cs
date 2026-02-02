using ElectricityAggregation;
using ElectricityAggregation.Services;
using ElectricityAggregation.Worker;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);

    builder.Logging.ClearProviders();
    builder.Services.AddSerilog((services, cfg) => cfg
        .ReadFrom.Configuration(builder.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", "ElectricityAggregation.Worker")
        .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"));

    var connStr = builder.Configuration.GetConnectionString("PostgresSQL")
        ?? throw new InvalidOperationException("Connection string required");

    Setup.RunMigrations(connStr);
    builder.Services.AddElectricityServices(connStr);

    builder.Services.AddOptions<ElectricityDataOptions>()
        .Bind(builder.Configuration.GetSection(ElectricityDataOptions.SectionName));

    builder.Services.AddOptions<WorkerOptions>()
        .Bind(builder.Configuration.GetSection(WorkerOptions.SectionName));

    builder.Services.AddHostedService<Worker>();

    var host = builder.Build();
    host.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Worker terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
