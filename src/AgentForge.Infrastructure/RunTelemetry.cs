using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OpenTelemetry;

namespace AgentForge.Infrastructure;

// Only export these known fields. Request headers, paths, keys and bodies are never logged.
public sealed class RunTelemetry(ILogger<RunTelemetry> logger) : BaseProcessor<Activity>
{
    public static Activity? Start(string name, Guid runId, Guid operationId) =>
        Fixture.Trace.StartActivity(name)?.SetTag("run.id", runId).SetTag("operation.id", operationId);

    public override void OnEnd(Activity span)
    {
        if (span.Source != Fixture.Trace || span.GetTagItem("operation.id") is not Guid operationId)
            return;
        logger.LogInformation(
            "{Event} Run {RunId} Operation {OperationId} Attempt {Attempt} Trace {TraceId} DurationMs {DurationMs}",
            span.OperationName, span.GetTagItem("run.id"), operationId, span.GetTagItem("attempt"),
            span.TraceId, span.Duration.TotalMilliseconds);
    }
}
