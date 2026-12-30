using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Connectors;
using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Projects;
using Npgsql;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace AgentForge.Tests;

public partial class DatabaseTests
{
    static async Task VerifySettings(Fixture service, Guid actor)
    {
        var definitions = SettingsRules.Definitions();
        var registry = new BackgroundReaders(service, definitions);
        var run = Guid.NewGuid();
        var attempt = Guid.NewGuid();
        Assert.Null(await registry.Resolve(attempt));
        var reader = await registry.Register("storefront", "catalog", run, attempt);
        Assert.Equal(reader, await registry.Register("storefront", "catalog", run, attempt));
        Assert.Equal(reader, await new BackgroundReaders(service, definitions).Resolve(attempt));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            registry.Register("finance", "catalog", run, Guid.NewGuid()));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            registry.Register("storefront", "scanner", run, Guid.NewGuid()));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            registry.Register("finance", "monitor", Guid.NewGuid(), attempt));
        Assert.Equal(reader, await registry.Resolve(attempt));
        var retry = await registry.Register("storefront", "catalog", run, Guid.NewGuid());
        Assert.Equal(reader, retry with { AttemptId = attempt });
        var independent = await registry.Register("finance", "monitor", Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal(independent, await registry.Resolve(independent.AttemptId));

        var keys = new InstallationKeys(service.Id, RandomNumberGenerator.GetBytes(32));
        var vault = new LocalCredentials(keys);
        var settings = new SettingsStore(service, definitions, keys, vault);
        var original = await settings.Read();
        var scope = new ProjectScope("storefront", "STORE", original.ConnectionId, original.Revision);
        var secret = "fictional-" + Guid.NewGuid().ToString("N");
        var input = new CredentialInput { Scope = scope, Secret = secret };
        await settings.Replace(actor, Guid.NewGuid(), scope.ProjectId, input);
        var exported = await settings.Read();
        Assert.False(JsonSerializer.Serialize(exported).Contains(secret, StringComparison.Ordinal));
        var reference = exported.CredentialReference!.Value;
        await using var db = new NpgsqlConnection(service.Connection);
        await db.OpenAsync();
        await using var read = new NpgsqlCommand("SELECT sealed_value FROM connectors.credentials", db);
        var sealedValue = (byte[])(await read.ExecuteScalarAsync())!;
        Assert.True(sealedValue.AsSpan().IndexOf(Encoding.UTF8.GetBytes(secret)) < 0);
        Assert.True(await vault.Check(db, scope.ConnectionId, reference, scope.TrackerScope));
        var wrongKeys = new InstallationKeys(service.Id, RandomNumberGenerator.GetBytes(32));
        var other = new LocalCredentials(wrongKeys);
        Assert.False(await other.Check(db, scope.ConnectionId, reference, scope.TrackerScope));
        Assert.False(await vault.Check(db, "other", reference, scope.TrackerScope));
        Assert.False(await vault.Check(db, scope.ConnectionId, reference, "UNKNOWN"));

        // Recreate the API services over the same installation and unchanged credential reference.
        scope = scope with { ExpectedRevision = exported.Revision };
        var receipt = await settings.Check(actor, Guid.NewGuid(), scope.ProjectId, scope);
        scope = scope with { ExpectedRevision = receipt.Revision };
        async Task AssertChecklist(SettingsStore store, bool verified)
        {
            var snapshot = await store.Read();
            Assert.Equal(receipt.Revision, snapshot.Revision);
            Assert.Equal(reference, snapshot.CredentialReference);
            Assert.All(snapshot.Projects, project => Assert.True(project.Setup.CredentialSaved));
            Assert.Equal(verified, snapshot.Projects.Single(p => p.Id == "storefront").Setup.ConnectionVerified);
            Assert.False(snapshot.Projects.Single(p => p.Id == "finance").Setup.ConnectionVerified);
        }
        await AssertChecklist(settings, true);
        var restarted = new SettingsStore(service, definitions, wrongKeys, other);
        await AssertChecklist(restarted, false);
        var failed = await Assert.ThrowsAsync<SettingsConflict>(() =>
            restarted.Check(actor, Guid.NewGuid(), scope.ProjectId, scope));
        Assert.Equal("connection_unavailable", failed.Code);
        await AssertChecklist(restarted, false);
        var restored = new SettingsStore(service, definitions, keys, new LocalCredentials(keys));
        await AssertChecklist(restored, true);
        await restored.Check(actor, Guid.NewGuid(), scope.ProjectId, scope);

        await using var permissions = new NpgsqlCommand("""
            SELECT has_table_privilege('access.settings_audit','UPDATE')
                OR has_table_privilege('access.simulations','UPDATE')
                OR has_table_privilege('access.read_audit','UPDATE')
                OR has_table_privilege('access.read_audit','DELETE')
                OR has_table_privilege('connectors.simulated_calls','DELETE')
                OR has_table_privilege('access.reader_attempts','DELETE')
                OR has_table_privilege('projects.repositories','INSERT')
                OR has_table_privilege('projects.projects','DELETE')
            """, db);
        Assert.Equal(false, await permissions.ExecuteScalarAsync());
    }
}
