using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Runs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Temporalio.Activities;
using Temporalio.Workflows;

namespace AgentForge.Infrastructure.Temporal;

[Workflow]
public sealed class FictionalWorkflow
{
    readonly HashSet<Guid> seen = [];
    readonly Queue<Guid> resumes = [];

    [WorkflowSignal]
    public Task Resume(Guid operationId)
    {
        if (seen.Add(operationId)) resumes.Enqueue(operationId);
        return Task.CompletedTask;
    }

    [WorkflowRun]
    public async Task Run(Guid runId, Guid startId)
    {
        var stage = await Decide(runId, startId);
        while (stage == Stage.Waiting)
        {
            await Workflow.WaitConditionAsync(() => resumes.Count > 0);
            stage = await Decide(runId, resumes.Dequeue());
        }
    }

    static Task<Stage> Decide(Guid runId, Guid operationId) =>
        Workflow.ExecuteActivityAsync((Decisions a) => a.Apply(runId, operationId), Policy.Database());
}

public static class Policy
{
    public static ActivityOptions Database() => Check(new ActivityOptions
    {
        StartToCloseTimeout = TimeSpan.FromSeconds(8),
        RetryPolicy = new() { MaximumAttempts = 3, InitialInterval = TimeSpan.FromSeconds(1) }
    });

    public static ActivityOptions Check(ActivityOptions options)
    {
        if (options.RetryPolicy is not { MaximumAttempts: > 0 and <= 3 })
            throw new ArgumentException("An explicit, bounded database retry policy is required.");
        return options;
    }
}

public sealed class Decisions(IServiceScopeFactory scopes, ILogger<Decisions> log)
{
    [Activity]
    public async Task<Stage> Apply(Guid runId, Guid operationId)
    {
        var info = ActivityExecutionContext.Current.Info;
        using var span = RunTelemetry.Start("worker.apply", runId, operationId);
        span?.SetTag("attempt", info.Attempt);
        if (info.WorkflowId != Dispatcher.WorkflowId(runId)) throw new InvalidOperationException("Wrong workflow");
        using var scope = scopes.CreateScope();
        Fault.StopAt("before-decision");
        var stage = await scope.ServiceProvider.GetRequiredService<RunStore>().Decide(runId, operationId, execution: info.WorkflowRunId);
        log.LogInformation("Operation {OperationId} recorded {Decision}", operationId, stage);
        if (stage == Stage.Completed) Fault.StopAt("after-completion");
        return stage;
    }
}

public static class Fault
{
    public static string? Point => Environment.GetEnvironmentVariable("AF_FAULT");

    public static void StopAt(string point)
    {
        if (Point != point) return;
        Console.Error.WriteLine($"Fictional crash at {point}");
        Environment.Exit(71);
    }
}
