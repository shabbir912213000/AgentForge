using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Xunit;

namespace AgentForge.Tests;

public class SettingsRules
{
    internal static ReaderDefinitions Definitions() => SettingsStore.LoadDefinitions(
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/AgentForge.Api/Definitions")));

    [Fact]
    public void File_definitions_are_versioned_and_unrecognized_settings_cannot_grant_access()
    {
        var definitions = Definitions();
        var previous = definitions.All.Single(d => d.Id == "analyzer");
        var upgraded = previous with { Version = previous.Version + 1 };
        var added = previous with { Id = "new-agent" };
        var changed = new ReaderDefinitions([upgraded, added]);
        Assert.NotEqual(previous.Digest(), upgraded.Digest());
        Assert.NotEqual(definitions.Revision, new ReaderDefinitions(definitions.All.Append(added)).Revision);
        Assert.Equal(definitions.Revision, new ReaderDefinitions(definitions.All.Reverse()).Revision);
        var saved = new Dictionary<(string, string, string), string>
        {
            [(previous.Id, previous.Digest(), "ReadRepository")] = "Allow",
            [(previous.Id, previous.Digest(), "ReadTickets")] = "Ask",
            [(added.Id, added.Digest(), "ReadTickets")] = "Unknown"
        };
        var grants = definitions.Effective(saved).Single(agent => agent.Definition.Id == previous.Id).Reads;
        Assert.Contains(grants, r => r.Policy == "Allow");
        Assert.Contains(grants, r => r.Policy == "Ask");
        Assert.All(changed.Effective(saved).SelectMany(a => a.Reads), r => Assert.Equal("Deny", r.Policy));
        Assert.Throws<InvalidOperationException>(() => new ReaderDefinitions([previous, previous]));
        Assert.Throws<InvalidOperationException>(() => new ReaderDefinitions([previous with { Version = 0 }]));
        Assert.Throws<InvalidOperationException>(() => new ReaderDefinitions([previous with { Actions = ["Publish"] }]));
        Assert.Throws<InvalidOperationException>(() => definitions.Background("finance", previous.Id, Guid.NewGuid(), Guid.NewGuid()));
        Assert.Throws<InvalidOperationException>(() => definitions.Background("finance", "monitor", Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public void Remapping_previews_existing_repository_readers_and_rejects_ambiguous_changes()
    {
        var definitions = Definitions();
        var scanner = definitions.All.Single(d => d.Id == "scanner");
        var agents = definitions.Effective(new Dictionary<(string, string, string), string>
        {
            [(scanner.Id, scanner.Digest(), "ReadRepository")] = "Allow"
        });
        var project = new ProjectView("finance", "Finance", "FIN", 1, new(false, false, true, false),
            [new("r3", "main")], new("Anyone", "Open"), agents);
        Repository[] catalog = [new("r3", "Ledger"), new("r4", "Common")];
        var change = new ProjectChange(new(project.Id, project.TrackerScope, "fictional", "1"),
            [new("r4", "dev")], project.Filter, agents.SelectMany(a => a.Reads).ToArray());
        var affected = ProjectSettings.Review(project, catalog, change);
        Assert.Equal(new AffectedAgent(scanner.Id, scanner.Name, "Allow", "Allow"), Assert.Single(affected));
        Assert.Empty(ProjectSettings.Review(project, catalog, change with { Mappings = project.Mappings }));
        foreach (var invalid in new[]
        {
            change with { Mappings = [new("unknown", "main")] },
            change with { Mappings = [new("r3", "main"), new("r3", "dev")] },
            change with { Mappings = [new("r3", "unsupported")] },
            change with { Filter = new("Other", "Open") },
            change with { Reads = [.. change.Reads.Skip(1), change.Reads.Last()] },
            change with { Reads = change.Reads.Select(r => r with { Policy = "Grant" }).ToArray() },
            change with { Reads = [] }
        })
            Assert.Equal("invalid_settings", Assert.Throws<SettingsConflict>(
                () => ProjectSettings.Review(project, catalog, invalid)).Code);
    }
}
