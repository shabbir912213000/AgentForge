using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgentForge.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "runs");

            migrationBuilder.CreateTable(
                name: "Runs",
                schema: "runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "text", nullable: false),
                    Stage = table.Column<string>(type: "text", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Runs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Commands",
                schema: "runs",
                columns: table => new
                {
                    OperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    Installation = table.Column<Guid>(type: "uuid", nullable: false),
                    Actor = table.Column<string>(type: "text", nullable: false),
                    Key = table.Column<string>(type: "text", nullable: false),
                    Action = table.Column<string>(type: "text", nullable: false),
                    Fingerprint = table.Column<string>(type: "text", nullable: false),
                    ExpectedRevision = table.Column<int>(type: "integer", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    NextCheck = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExecutionId = table.Column<string>(type: "text", nullable: true),
                    Disposition = table.Column<string>(type: "text", nullable: false),
                    Decision = table.Column<string>(type: "text", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Commands", x => x.OperationId);
                    table.ForeignKey(
                        name: "FK_Commands_Runs_RunId",
                        column: x => x.RunId,
                        principalSchema: "runs",
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Commands_Disposition_NextCheck",
                schema: "runs",
                table: "Commands",
                columns: new[] { "Disposition", "NextCheck" });

            migrationBuilder.CreateIndex(
                name: "IX_Commands_Installation_Actor_Action_Key",
                schema: "runs",
                table: "Commands",
                columns: new[] { "Installation", "Actor", "Action", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Commands_RunId_Action",
                schema: "runs",
                table: "Commands",
                columns: new[] { "RunId", "Action" },
                unique: true,
                filter: "\"Disposition\" <> 'Superseded' AND \"Disposition\" <> 'Rejected'");
            migrationBuilder.Sql("""
                GRANT USAGE ON SCHEMA runs TO fixture_service;
                GRANT SELECT, INSERT, UPDATE ON ALL TABLES IN SCHEMA runs TO fixture_service;
                GRANT SELECT ON public."__EFMigrationsHistory" TO fixture_service;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Commands",
                schema: "runs");

            migrationBuilder.DropTable(
                name: "Runs",
                schema: "runs");
        }
    }
}
