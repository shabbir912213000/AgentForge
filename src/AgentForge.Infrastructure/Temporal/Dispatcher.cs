using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Runs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Temporalio.Api.Enums.V1;
using Temporalio.Client;
using Temporalio.Exceptions;

namespace AgentForge.Infrastructure.Temporal;

public sealed class Dispatcher(Fixture fixture, IServiceScopeFactory scopes,
    ILogger<Dispatcher> log, TimeProvider clock)
{
    public static string WorkflowId(Guid runId) => $"fictional-{runId:N}";

    public async Task Tick(ITemporalClient client, CancellationToken token)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RunDatabase>();
        var now = clock.GetUtcNow();
        var cmd = await db.Commands.AsNoTracking().Where(c => c.Installation == fixture.Id &&
            c.Disposition == Disposition.Pending && c.NextCheck <= now)
            .OrderBy(c => c.NextCheck).FirstOrDefaultAsync(token);
        if (cmd == null) return;

        using var span = RunTelemetry.Start("outbox.deliver", cmd.RunId, cmd.OperationId);
        var pending = db.Commands.Where(c => c.OperationId == cmd.OperationId && c.Disposition == Disposition.Pending);
        // Mark a start uncertain BEFORE the RPC. A later NotFound cannot distinguish
        // an unsent request from expired history, so never start that run a second time.
        var firstSend = cmd.Action == ActionKind.Start && !cmd.StartAttempted && cmd.ExecutionId == null;
        if (await pending.Where(c => c.NextCheck <= now && c.StartAttempted == cmd.StartAttempted)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.NextCheck, now.AddSeconds(3))
                .SetProperty(c => c.StartAttempted, cmd.StartAttempted || firstSend), token) == 0)
            return;

        var workflowId = WorkflowId(cmd.RunId);
        var execution = cmd.ExecutionId;
        using var delivery = RunTelemetry.Start("temporal.dispatch", cmd.RunId, cmd.OperationId);
        try
        {
            if (firstSend)
            {
                try
                {
                    var handle = await client.StartWorkflowAsync((FictionalWorkflow w) =>
                        w.Run(cmd.RunId, cmd.OperationId), new(workflowId, fixture.Queue)
                        { IdReusePolicy = WorkflowIdReusePolicy.RejectDuplicate });
                    execution = handle.ResultRunId;
                }
                catch (WorkflowAlreadyStartedException duplicate)
                {
                    execution = duplicate.RunId;
                }
            }
            else
            {
                var handle = client.GetWorkflowHandle<FictionalWorkflow>(workflowId, execution);
                var current = await handle.DescribeAsync();
                if (current.Status != WorkflowExecutionStatus.Running)
                {
                    await ReconcileClosed(scope, cmd);
                    return;
                }
                execution = current.RunId;
                if (cmd.Action == ActionKind.Resume)
                    await client.GetWorkflowHandle<FictionalWorkflow>(workflowId, execution)
                        .SignalAsync(w => w.Resume(cmd.OperationId));
            }
            log.LogInformation("Sent {Action} {OperationId}, awaiting durable decision", cmd.Action, cmd.OperationId);
            Fault.StopAt("after-send");
            await pending.ExecuteUpdateAsync(s => s.SetProperty(c => c.ExecutionId, execution), token);
        }
        catch (RpcException ex) when (ex.Code == RpcException.StatusCode.NotFound)
        {
            await ReconcileClosed(scope, cmd);
        }
    }

    // The activity may have committed between the poll and a closed/missing history.
    // Re-read under the same run lock and preserve any original decision.
    static Task<Stage> ReconcileClosed(IServiceScope scope, Command command) =>
        scope.ServiceProvider.GetRequiredService<RunStore>().Decide(command.RunId, command.OperationId, lost: true);
}
