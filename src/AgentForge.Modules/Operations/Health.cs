namespace AgentForge.Modules.Operations;

public sealed record ServiceHealth(string Component, string Status, DateTimeOffset CheckedAt,
    DateTimeOffset? LastSuccessAt, string AffectedWork, string Recovery);

public sealed record LocalState(bool WorkerLease, long PendingCommands, DateTimeOffset? OldestPending,
    bool CredentialConfigured, bool CredentialReadable, int UncheckedProjects, DateTimeOffset? LastConnectionCheck);

public sealed record HealthSnapshot(DateTimeOffset CheckedAt, long? PendingCommands, ServiceHealth[] Services)
{
    public static HealthSnapshot Observe(DateTimeOffset now, LocalState? state, bool temporal,
        HealthSnapshot? previous)
    {
        DateTimeOffset? Last(string component) =>
            previous?.Services.SingleOrDefault(x => x.Component == component)?.LastSuccessAt;

        ServiceHealth Check(string component, bool? available, string impact, string recovery) =>
            new(component, available switch { true => "Healthy", false => "Unavailable", null => "Unknown" },
                now, available == true ? now : Last(component), impact, recovery);

        var commands = state == null ? "Run commands" : $"{state.PendingCommands} pending run commands";
        var backlog = state?.PendingCommands > 0 && (!state.WorkerLease || !temporal ||
            state.OldestPending <= now.AddMinutes(-5));
        var outbox = backlog
            ? new ServiceHealth("Outbox", "Delayed", now, Last("Outbox"), commands,
                "Check Temporal and the worker, then inspect the existing receipts. Do not resubmit.")
            : Check("Outbox", state == null ? null : true, commands, "Check storage and refresh the receipts.");

        var connection = state == null
            ? Check("Connection", null, "Simulated reads", "Check storage before testing the connection.")
            : new ServiceHealth("Connection", !state.CredentialConfigured ? "Setup required" :
                !state.CredentialReadable ? "Unavailable" : state.UncheckedProjects > 0 ? "Setup required" : "Healthy",
                now, state.LastConnectionCheck, $"Simulated reads · {state.UncheckedProjects} unchecked projects",
                "In Settings, verify the local credential and test the connection for each project.");

        return new(now, state?.PendingCommands,
        [
            Check("API", true, "Console and operator requests", "Check the local API process and sign in again."),
            Check("Temporal", temporal, commands, "Restore the local Temporal service and refresh receipts."),
            Check("Worker", state?.WorkerLease, commands,
                "Check the worker lease and process. Restart a stopped worker on this installation."),
            Check("Storage", state != null, "PostgreSQL state and audit reads",
                "Check the local database and its persistent volume."),
            outbox,
            connection,
            new("Models", "Disabled", now, null, "No model work in this simulation",
                "No action required. Monitoring and direct controls work with models disabled.")
        ]);
    }
}
