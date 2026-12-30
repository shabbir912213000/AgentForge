using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentForge.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrackStartDispatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "StartAttempted",
                schema: "runs",
                table: "Commands",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // The previous sender advanced NextCheck before calling Temporal.
            migrationBuilder.Sql("""
                UPDATE runs."Commands" SET "StartAttempted" = true
                WHERE "Action" = 'Start' AND ("NextCheck" > "SubmittedAt" OR "ExecutionId" IS NOT NULL)
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StartAttempted",
                schema: "runs",
                table: "Commands");
        }
    }
}
