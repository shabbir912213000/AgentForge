using AgentForge.Modules.Runs;
using Microsoft.EntityFrameworkCore;

namespace AgentForge.Infrastructure.Persistence;

public sealed class RunStore(RunDatabase db, Fixture fixture, TimeProvider clock) : ICommandStore
{
    public async Task<Submission> Submit(Guid actor, SubmissionIntent intent)
    {
        var actorId = actor.ToString("D");
        await using var tx = await db.Database.BeginTransactionAsync();
        // Serialize even the first use of a key, before a command row exists.
        var scope = $"{fixture.Id}/{actorId}/{intent.Action}/{intent.Key}";
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({scope}, 0))");
        var existing = await db.Commands.AsNoTracking().SingleOrDefaultAsync(c => c.Installation == fixture.Id &&
            c.Actor == actorId && c.Action == intent.Action && c.Key == intent.Key);
        if (existing != null) return intent.Replay(existing);

        Run run;
        string? execution = null;
        if (intent is StartIntent start)
        {
            run = start.NewRun();
            db.Runs.Add(run);
        }
        else if (intent is ResumeIntent resume)
        {
            var found = await LockRun(resume.RunId);
            if (found == null) return new(null, "unknown_run");
            var pending = await db.Commands.AnyAsync(c => c.RunId == found.Id &&
                c.Action == ActionKind.Resume && c.Disposition == Disposition.Pending);
            if (resume.Conflict(found, pending) is { } error) return new(null, error);
            run = found;
            execution = await db.Commands.Where(c => c.RunId == found.Id && c.Action == ActionKind.Start)
                .Select(c => c.ExecutionId).SingleAsync();
        }
        else throw new ArgumentException("Unknown command");

        // PostgreSQL timestamps retain microseconds. Return the exact persisted precision.
        var instant = clock.GetUtcNow();
        var cmd = intent.Create(fixture.Id, actorId, run.Id, instant.AddTicks(-(instant.Ticks % 10)));
        cmd.ExecutionId = execution;
        db.Commands.Add(cmd);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(cmd.Receipt());
    }

    Task<Run?> LockRun(Guid id) => db.Runs.FromSql(
        $"SELECT * FROM runs.\"Runs\" WHERE \"Id\" = {id} FOR UPDATE")
        .SingleOrDefaultAsync(r => r.History.Any(c => c.Installation == fixture.Id));

    public async Task<Stage> Decide(Guid runId, Guid operationId, bool lost = false, string? execution = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var run = await LockRun(runId) ?? throw new InvalidOperationException("Unknown run");
        var cmd = await db.Commands.SingleOrDefaultAsync(c => c.RunId == runId &&
            c.OperationId == operationId && c.Installation == fixture.Id);
        // A signal can contain an unknown or foreign request. It cannot change this run.
        if (cmd == null || execution != null && cmd.ExecutionId != null && execution != cmd.ExecutionId)
            return run.Stage;
        cmd.ExecutionId ??= execution;
        var result = run.Apply(cmd, clock.GetUtcNow(), lost);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return result;
    }

    public async Task<Receipt?> Lookup(Guid operationId) =>
        (await db.Commands.AsNoTracking().SingleOrDefaultAsync(x =>
            x.OperationId == operationId && x.Installation == fixture.Id))?.Receipt();

    public async Task<Snapshot?> Inspect(Guid id)
    {
        var run = await db.Runs.AsNoTracking().Include(r => r.History.Where(c => c.Installation == fixture.Id))
            .SingleOrDefaultAsync(r => r.Id == id && r.History.Any(c => c.Installation == fixture.Id));
        return run == null ? null : new(run.Id, run.Label, run.Stage, run.Revision,
            run.History.OrderBy(c => c.Action).Select(c => c.Receipt()).ToArray());
    }
}
