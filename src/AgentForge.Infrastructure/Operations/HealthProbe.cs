using AgentForge.Infrastructure.Connectors;
using AgentForge.Modules.Operations;
using Npgsql;
using Temporalio.Client;

namespace AgentForge.Infrastructure.Operations;

// One sampler per API process. Browser refreshes only read the latest snapshot.
// The lease is an ownership signal, not proof of progress or authority to replace a worker.
public sealed class HealthProbe(Fixture fixture, IConnectorCredentials credentials, TimeProvider clock)
{
    readonly TaskCompletionSource<HealthSnapshot> first = new(TaskCreationOptions.RunContinuationsAsynchronously);
    volatile HealthSnapshot? latest;
    TemporalConnection? connection;
    Task<bool>? probing;

    public Task<HealthSnapshot> Read(CancellationToken token) => latest is { } snapshot
        ? Task.FromResult(snapshot) : first.Task.WaitAsync(token);

    public async Task Sample(CancellationToken token)
    {
        var temporal = CheckTemporal(token);
        LocalState? state;
        try { state = await Local(token); }
        catch (Exception) when (!token.IsCancellationRequested) { state = null; }
        var healthy = await temporal;
        token.ThrowIfCancellationRequested();
        latest = HealthSnapshot.Observe(clock.GetUtcNow(), state, healthy, latest);
        first.TrySetResult(latest);
    }

    async Task<bool> CheckTemporal(CancellationToken token)
    {
        if ((fixture.Profile, fixture.Temporal) is not (("hybrid", "127.0.0.1:57233") or ("compose", "temporal:7233")))
            return false;
        try
        {
            connection ??= TemporalConnection.CreateLazy(new(fixture.Temporal));
            var timeout = TimeSpan.FromSeconds(2);
            // The first lazy connection can outlive the RPC timeout. Never pile up attempts.
            probing ??= connection.CheckHealthAsync(connection.WorkflowService,
                new() { Timeout = timeout, Retry = false, CancellationToken = token });
            return await probing.WaitAsync(timeout, token);
        }
        catch (Exception) when (!token.IsCancellationRequested) { return false; }
        finally
        {
            if (probing?.IsCompleted == true) probing = null;
        }
    }

    async Task<LocalState> Local(CancellationToken token)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync(token);
        // Fixture.AcquireWorker holds the 64-bit advisory lock 7411001 for this
        // database. Observe pg_locks without acquiring or releasing the lease.
        await using var check = new NpgsqlCommand("""
            SELECT EXISTS (
                SELECT FROM pg_locks WHERE locktype='advisory' AND granted AND mode='ExclusiveLock'
                AND database=(SELECT oid FROM pg_database WHERE datname=current_database())
                AND classid=0 AND objid=7411001 AND objsubid=1),
                (SELECT count(*) FROM runs."Commands" WHERE "Installation"=$1 AND "Disposition"='Pending'),
                (SELECT min("SubmittedAt") FROM runs."Commands" WHERE "Installation"=$1 AND "Disposition"='Pending'),
                c.id,c.credential_ref,
                (SELECT count(*)::int FROM projects.projects p WHERE p.connection=c.id
                    AND (p.checked_ref IS NULL OR p.checked_ref IS DISTINCT FROM c.credential_ref)),
                (SELECT max(recorded_at) FROM access.settings_audit WHERE installation=$1 AND operation='operator-check')
            FROM projects.connections c WHERE installation=$1
            """, db) { CommandTimeout = 3 };
        check.Parameters.AddWithValue(fixture.Id);
        await using var row = await check.ExecuteReaderAsync(token);
        if (!await row.ReadAsync(token)) throw new InvalidOperationException("Missing connection.");
        DateTimeOffset? At(int index) => row.IsDBNull(index) ? null : row.GetFieldValue<DateTimeOffset>(index);
        var id = row.GetString(3);
        Guid? reference = row.IsDBNull(4) ? null : row.GetGuid(4);
        var state = new LocalState(row.GetBoolean(0), row.GetInt64(1), At(2), reference.HasValue,
            false, row.GetInt32(5), At(6));
        await row.CloseAsync();
        // No scoped connection test, provider request or model inference here.
        return reference is Guid stored
            ? state with { CredentialReadable = await credentials.CanResolveLocally(db, id, stored) }
            : state;
    }
}
