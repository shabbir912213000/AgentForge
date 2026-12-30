using Temporalio.Worker.Interceptors;

namespace AgentForge.Infrastructure.Temporal;

// Enforce at scheduling time, even if a workflow bypasses the options factory.
public sealed class RetryGuard : IWorkerInterceptor
{
    public WorkflowInboundInterceptor InterceptWorkflow(WorkflowInboundInterceptor next) => new Inbound(next);

    sealed class Inbound(WorkflowInboundInterceptor next) : WorkflowInboundInterceptor(next)
    {
        public override void Init(WorkflowOutboundInterceptor outbound) => base.Init(new Outbound(outbound));
    }

    public sealed class Outbound(WorkflowOutboundInterceptor next) : WorkflowOutboundInterceptor(next)
    {
        public override Task<TResult> ScheduleActivityAsync<TResult>(ScheduleActivityInput input)
        {
            Validate(input.Activity, input.Options.RetryPolicy?.MaximumAttempts);
            return base.ScheduleActivityAsync<TResult>(input);
        }

        public override Task<TResult> ScheduleLocalActivityAsync<TResult>(ScheduleLocalActivityInput input)
        {
            Validate(input.Activity, input.Options.RetryPolicy?.MaximumAttempts);
            return base.ScheduleLocalActivityAsync<TResult>(input);
        }

        static void Validate(string activity, int? attempts)
        {
            var limit = activity == nameof(Decisions.Apply) ? 3 : 1;
            if (attempts is null or < 1 || attempts > limit)
                throw new ArgumentException("Activity requires an explicit bounded retry policy.");
        }
    }
}
