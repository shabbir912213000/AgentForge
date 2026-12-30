using AgentForge.Modules.Access;
using Npgsql;

namespace AgentForge.Infrastructure.Connectors;

// Local fixture only. The simulated MCP search contract is the one capability
// missing from the native simulator. No discovery or arbitrary tool invocation.
internal sealed class SimulatedReads(IConnectorCredentials credentials)
{
    public async Task<ReadEvidence?> Read(NpgsqlConnection db, Guid decision, string connection,
        Guid? reference, ReadCapability capability, ReadTarget target)
    {
        if (connection != "fictional" || reference is not Guid saved ||
            !await credentials.CanResolveLocally(db, connection, saved)) return null;

        await using var call = new NpgsqlCommand("""
            INSERT INTO connectors.simulated_calls (decision_id,route) VALUES ($1,$2)
            """, db);
        call.Parameters.AddWithValue(decision);
        call.Parameters.AddWithValue(capability.Route);
        await call.ExecuteNonQueryAsync();

        // Simulate a broad result set on a shared connection. Expose only the
        // authorized hit, never the raw list, count, or adjacent restricted data.
        var candidates = capability.Route switch
        {
            "Native" => NativeLookup(target.ResourceId),
            "MCP" => Search(capability.Action),
            "Cache" => Cache,
            "Graph" => Neighbors,
            _ => []
        };
        return candidates.SingleOrDefault(hit =>
            hit.ResourceId == target.ResourceId && hit.Revision == target.Revision);
    }

    static readonly ReadEvidence[] Tickets = [
        new("STORE", "ticket-v1", "Storefront · Update checkout"),
        new("FIN", "ticket-v1", "Finance · Reconcile balances")
    ];
    static readonly ReadEvidence[] Repositories = Revisions([
        ("r1", "Portal · <strong>Checkout</strong>"),
        ("r2", "Orders · Shipment"),
        ("r3", "Ledger · Journal entries"),
        ("r4", "Common · Currency contract")
    ]);
    static readonly ReadEvidence[] Cache = Repositories.Select(hit =>
        hit with { Content = "Cached · " + hit.Content }).ToArray();
    // Each node is a neighbor of the fictional connection's catalog root.
    static readonly ReadEvidence[] Neighbors = Repositories.Select(hit =>
        hit with { Content = "Catalog links to " + hit.Content }).ToArray();

    static ReadEvidence[] Revisions((string Id, string Content)[] sources) =>
        sources.SelectMany(source => new[] { "main-v1", "dev-v1" }.Select(revision =>
            new ReadEvidence(source.Id, revision, source.Content))).ToArray();

    static ReadEvidence[] NativeLookup(string resource) =>
        Repositories.Concat(Tickets).Where(hit => hit.ResourceId == resource).ToArray();

    static ReadEvidence[] Search(string action) => action == "ReadTickets" ? Tickets : Repositories;
}
