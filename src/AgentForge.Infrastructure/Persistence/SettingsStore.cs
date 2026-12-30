using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentForge.Infrastructure.Connectors;
using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Npgsql;

namespace AgentForge.Infrastructure.Persistence;

public sealed class SettingsStore(Fixture fixture, ReaderDefinitions definitions, InstallationKeys keys,
    IConnectorCredentials credentials)
{
    public static ReaderDefinitions LoadDefinitions(string directory)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            AllowDuplicateProperties = false
        };
        var files = Directory.GetFiles(directory, "*.json");
        var definitions = new ReaderDefinitions(files.SelectMany(path =>
            JsonSerializer.Deserialize<ReaderDefinition[]>(File.ReadAllBytes(path), options)
                ?? throw new InvalidOperationException("Missing reader definitions.")));
        foreach (var id in new[] { "catalog", "scanner", "monitor" })
            if (!definitions.All.Any(d => d.Id == id && d.Kind == "Background"))
                throw new InvalidOperationException("Missing background reader.");
        return definitions;
    }

    public async Task<SettingsSnapshot> Read()
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
        var snapshot = await Snapshot(db, write: false);
        await tx.CommitAsync();
        return snapshot;
    }

    public async Task<SettingsPreview> Preview(Guid actor, string project, ProjectChange change)
    {
        var snapshot = await Read();
        var selected = ProjectSettings.RequireScope(snapshot, project, change.Scope);
        return Review(actor, snapshot, selected, change);
    }

    SettingsPreview Review(Guid actor, SettingsSnapshot snapshot, ProjectView project, ProjectChange change)
    {
        var affected = ProjectSettings.Review(project, snapshot.Catalog, change);
        var token = Convert.ToHexString(keys.Sign(new { Purpose = "preview", actor, change }));
        // Synthetic preview only. S3 performs discovery through the Gateway.
        (string Assignee, string Status)[] samples = [("AssignedToMe", "Open"), ("Other", "Open"), ("AssignedToMe", "InProgress")];
        int matches = samples.Count(t =>
            (change.Filter.Assignee == "Anyone" || t.Assignee == change.Filter.Assignee) &&
            (change.Filter.Status == "Any" || t.Status == change.Filter.Status));
        return new(token, affected, matches);
    }

    public Task<SettingsReceipt> Save(Guid actor, Guid key, string project, SaveProject request) =>
        Commit(actor, key, "project", project, request.Change?.Scope, request, async (db, snapshot, selected) =>
        {
            var change = request.Change!;
            if (Review(actor, snapshot, selected, change).Token != request.PreviewToken)
                throw new SettingsConflict("preview_required");
            await Execute(db, """
                UPDATE projects.projects SET revision=revision+1, assignee=$2, status=$3, reviewed_definitions=$4
                WHERE id=$1
                """, project, change.Filter.Assignee, change.Filter.Status, definitions.Revision);
            await Execute(db, "DELETE FROM projects.mappings WHERE project=$1", project);
            foreach (var mapping in change.Mappings)
                await Execute(db, "INSERT INTO projects.mappings VALUES ($1,$2,$3,$4)",
                    snapshot.ConnectionId, project, mapping.RepositoryId, mapping.Target);
            await Execute(db, "DELETE FROM access.read_settings WHERE project=$1", project);
            foreach (var read in change.Reads)
                await Execute(db, "INSERT INTO access.read_settings VALUES ($1,$2,$3,$4,$5)",
                    project, read.AgentId, definitions.All.Single(d => d.Id == read.AgentId).Digest(), read.Action, read.Policy);
        });

    public Task<SettingsReceipt> Replace(Guid actor, Guid key, string project, CredentialInput input) =>
        Commit(actor, key, "credential", project, input.Scope, input, async (db, snapshot, _) =>
        {
            var reference = await credentials.Replace(db, snapshot.ConnectionId, snapshot.CredentialReference, input.Secret);
            await Execute(db, "UPDATE projects.connections SET credential_ref=$1 WHERE installation=$2", reference, fixture.Id);
            await Execute(db, "UPDATE projects.projects SET checked_ref=NULL WHERE connection=$1", snapshot.ConnectionId);
        });

    public Task<SettingsReceipt> Check(Guid actor, Guid key, string project, ProjectScope scope) =>
        Commit(actor, key, "operator-check", project, scope, scope, async (db, snapshot, selected) =>
        {
            if ((await DispatchGate.Load(db, fixture.Id)).Emergency)
                throw new SettingsConflict("emergency_hold");
            if (snapshot.CredentialReference is not Guid reference ||
                !await credentials.Check(db, snapshot.ConnectionId, reference, selected.TrackerScope))
                throw new SettingsConflict("connection_unavailable");
            await Execute(db, "UPDATE projects.projects SET checked_ref=$1 WHERE id=$2", reference, project);
        });

    async Task<SettingsReceipt> Commit(Guid actor, Guid key, string operation, string project, ProjectScope? scope,
        object request, Func<NpgsqlConnection, SettingsSnapshot, ProjectView, Task> apply)
    {
        if (key == Guid.Empty) throw new SettingsConflict("invalid_request");
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        // The one connection is shared. Serialize credential replacement,
        // operator checks and settings writes against the same snapshot.
        var current = await Snapshot(db, write: true);
        var fingerprint = keys.Sign(new { operation, project, request });
        await using var previous = new NpgsqlCommand("""
            SELECT fingerprint,revision FROM access.settings_audit
            WHERE installation=$1 AND actor=$2 AND operation=$3 AND request_id=$4
            """, db);
        previous.Parameters.AddWithValue(fixture.Id);
        previous.Parameters.AddWithValue(actor);
        previous.Parameters.AddWithValue(operation);
        previous.Parameters.AddWithValue(key);
        await using (var row = await previous.ExecuteReaderAsync())
        {
            if (await row.ReadAsync())
            {
                if (!CryptographicOperations.FixedTimeEquals(row.GetFieldValue<byte[]>(0), fingerprint))
                    throw new SettingsConflict("key_conflict");
                return new(row.GetString(1));
            }
        }
        var selected = ProjectSettings.RequireScope(current, project, scope);
        await apply(db, current, selected);
        await using var increment = new NpgsqlCommand("""
            UPDATE projects.connections SET revision=revision+1 WHERE installation=$1 RETURNING revision
            """, db);
        increment.Parameters.AddWithValue(fixture.Id);
        var revision = Revision((int)(await increment.ExecuteScalarAsync())!);
        // A settings edit invalidates the shared simulation revision. Revoke
        // access to staged fragments before the new revision becomes visible.
        await DispatchGate.IsolateStale(db, revision);
        await Execute(db, """
            INSERT INTO access.settings_audit (installation,actor,operation,request_id,project,fingerprint,revision)
            VALUES ($1,$2,$3,$4,$5,$6,$7)
            """, fixture.Id, actor, operation, key, project, fingerprint, revision);
        await tx.CommitAsync();
        return new(revision);
    }

    string Revision(int number) => $"{number}-{definitions.Revision}";

    internal async Task Promote(NpgsqlConnection db, SettingsSnapshot current, Guid actor, Guid key,
        string project, string reader, string[] actions, byte[] fingerprint)
    {
        var digest = definitions.All.Single(d => d.Id == reader).Digest();
        foreach (var action in actions)
        {
            await using var remove = new NpgsqlCommand("""
                DELETE FROM access.read_settings
                WHERE project=$1 AND agent=$2 AND action=$3 AND definition_digest=$4 AND policy='Ask'
                """, db);
            remove.Parameters.AddWithValue(project);
            remove.Parameters.AddWithValue(reader);
            remove.Parameters.AddWithValue(action);
            remove.Parameters.AddWithValue(digest);
            if (await remove.ExecuteNonQueryAsync() != 1) throw new SettingsConflict("permission_stale");
            await Execute(db, "INSERT INTO access.read_settings VALUES ($1,$2,$3,$4,'Allow')",
                project, reader, digest, action);
        }
        await Execute(db, "UPDATE projects.projects SET revision=revision+1 WHERE id=$1", project);
        await Execute(db, "UPDATE projects.connections SET revision=revision+1 WHERE installation=$1", fixture.Id);
        var revision = (await ForAccess(db)).Revision;
        await Execute(db, "INSERT INTO access.permission_promotions VALUES ($1,$2)", current.Revision, revision);
        await Execute(db, """
            INSERT INTO access.settings_audit (installation,actor,operation,request_id,project,fingerprint,revision)
            VALUES ($1,$2,'always-allow',$3,$4,$5,$6)
            """, fixture.Id, actor, key, project, fingerprint, revision);
    }

    // The simulator is local and synchronous. Keep its settings stable through
    // authorization, fixture lookup and audit without opening the vault here.
    internal Task<SettingsSnapshot> ForAccess(NpgsqlConnection db) => Snapshot(db, write: true);

    async Task<SettingsSnapshot> Snapshot(NpgsqlConnection db, bool write)
    {
        await using var connection = new NpgsqlCommand(write
            ? "SELECT id,revision,credential_ref FROM projects.connections WHERE installation=$1 FOR UPDATE"
            : "SELECT id,revision,credential_ref FROM projects.connections WHERE installation=$1", db);
        connection.Parameters.AddWithValue(fixture.Id);
        string id, revision;
        Guid? reference;
        await using (var row = await connection.ExecuteReaderAsync())
        {
            if (!await row.ReadAsync()) throw new InvalidOperationException("Missing fictional connection.");
            id = row.GetString(0);
            revision = Revision(row.GetInt32(1));
            reference = row.IsDBNull(2) ? null : row.GetGuid(2);
        }
        // Only the read view needs the checklist. Resolve once for the shared connection.
        // Writes validate scope before any credential operation.
        var readable = !write && reference is Guid saved && await credentials.CanResolveLocally(db, id, saved);
        var catalog = new List<Repository>();
        var mappings = new List<(string Project, RepositoryMapping Mapping)>();
        var grants = new List<(string Project, string Agent, string Digest, string Action, string Policy)>();
        var projects = new List<ProjectView>();
        await using var query = new NpgsqlCommand("""
            SELECT id,name FROM projects.repositories ORDER BY id;
            SELECT project,repository,target FROM projects.mappings ORDER BY project,repository;
            SELECT project,agent,definition_digest,action,policy FROM access.read_settings;
            SELECT id,name,tracker_scope,revision,assignee,status,checked_ref,reviewed_definitions
            FROM projects.projects ORDER BY id DESC
            """, db);
        await using var data = await query.ExecuteReaderAsync();
        while (await data.ReadAsync()) catalog.Add(new(data.GetString(0), data.GetString(1)));
        await data.NextResultAsync();
        while (await data.ReadAsync()) mappings.Add((data.GetString(0), new(data.GetString(1), data.GetString(2))));
        await data.NextResultAsync();
        while (await data.ReadAsync())
            grants.Add((data.GetString(0), data.GetString(1), data.GetString(2), data.GetString(3), data.GetString(4)));
        await data.NextResultAsync();
        while (await data.ReadAsync())
        {
            var project = data.GetString(0);
            var mapped = mappings.Where(m => m.Project == project).Select(m => m.Mapping).ToArray();
            var agents = definitions.Effective(grants.Where(g => g.Project == project)
                .ToDictionary(g => (g.Agent, g.Digest, g.Action), g => g.Policy));
            var setup = new SetupChecklist(reference.HasValue, readable && !data.IsDBNull(6) && data.GetGuid(6) == reference,
                mapped.Length > 0, !data.IsDBNull(7) && data.GetString(7) == definitions.Revision);
            projects.Add(new(project, data.GetString(1), data.GetString(2), data.GetInt32(3), setup,
                mapped, new(data.GetString(4), data.GetString(5)), agents));
        }
        return new(revision, id, reference, catalog.ToArray(), projects.ToArray());
    }

    static async Task Execute(NpgsqlConnection db, string sql, params object[] values)
    {
        await using var cmd = new NpgsqlCommand(sql, db);
        foreach (var value in values) cmd.Parameters.AddWithValue(value);
        await cmd.ExecuteNonQueryAsync();
    }
}
