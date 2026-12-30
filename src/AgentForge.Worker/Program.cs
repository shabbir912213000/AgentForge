using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Temporal;
using Npgsql;
using Temporalio.Client;
using Temporalio.Worker;

var fixture = await Fixture.LoadAsync();
await using var lease = await fixture.AcquireWorker();
var builder = Host.CreateApplicationBuilder(args);
fixture.Register(builder.Services);
builder.Services.AddSingleton<Decisions>();
builder.Services.AddSingleton<Dispatcher>();
builder.Services.AddSingleton(lease);
builder.Services.AddHostedService<Worker>();
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
await builder.Build().RunAsync();

sealed class Worker(Fixture fixture, NpgsqlConnection lease, Decisions activities,
    Dispatcher dispatcher, ILogger<Worker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var client = await TemporalClient.ConnectAsync(new(fixture.Temporal));
        using var worker = new TemporalWorker(client, new TemporalWorkerOptions(fixture.Queue) { Interceptors = [new RetryGuard()] }
            .AddWorkflow<FictionalWorkflow>().AddAllActivities(activities));
        log.LogInformation("Worker ready {Profile} {Installation}", fixture.Profile, fixture.Id);
        // In this fault case no poller can race the post-send process exit.
        var poll = Fault.Point == "after-send" ? Task.Delay(Timeout.Infinite, stoppingToken)
            : worker.ExecuteAsync(stoppingToken);
        while (!poll.IsCompleted)
        {
            await using var check = new NpgsqlCommand("SELECT 1", lease);
            await check.ExecuteScalarAsync(stoppingToken);
            try
            {
                await dispatcher.Tick(client, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Dispatch interrupted ({ErrorType}), checking pending decisions again", ex.GetType().Name);
            }
            await Task.Delay(300, stoppingToken);
        }
        await poll;
    }
}
