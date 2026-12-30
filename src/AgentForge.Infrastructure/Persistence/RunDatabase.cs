using AgentForge.Modules.Runs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AgentForge.Infrastructure.Persistence;

public sealed class RunDatabase(DbContextOptions<RunDatabase> options) : DbContext(options)
{
    public DbSet<Run> Runs => Set<Run>();
    public DbSet<Command> Commands => Set<Command>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasDefaultSchema("runs");
        var run = model.Entity<Run>();
        run.Property(x => x.Stage).HasConversion<string>();
        run.HasMany(x => x.History).WithOne().HasForeignKey(x => x.RunId);
        var command = model.Entity<Command>();
        command.HasKey(x => x.OperationId);
        command.HasIndex(x => new { x.Installation, x.Actor, x.Action, x.Key }).IsUnique();
        command.HasIndex(x => new { x.Disposition, x.NextCheck });
        command.HasIndex(x => new { x.RunId, x.Action }).IsUnique()
            .HasFilter("\"Disposition\" <> 'Superseded' AND \"Disposition\" <> 'Rejected'");
        command.Property(x => x.Action).HasConversion<string>();
        command.Property(x => x.Disposition).HasConversion<string>();
        command.Property(x => x.Decision).HasConversion<string>();
    }

    public static DbContextOptions<RunDatabase> Options(string connection) =>
        new DbContextOptionsBuilder<RunDatabase>().UseNpgsql(connection).Options;
}

public sealed class DesignFactory : IDesignTimeDbContextFactory<RunDatabase>
{
    public RunDatabase CreateDbContext(string[] args) => new(RunDatabase.Options("Database=fictional"));
}
