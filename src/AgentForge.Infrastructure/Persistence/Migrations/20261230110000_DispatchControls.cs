using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AgentForge.Infrastructure.Persistence.Migrations;

[DbContext(typeof(RunDatabase))]
[Migration("20261230110000_DispatchControls")]
public sealed class DispatchControls : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE access.control_commands (
            installation uuid NOT NULL REFERENCES public.installation,
            actor uuid NOT NULL REFERENCES access.operators(actor),
            id uuid NOT NULL,
            sequence bigint GENERATED ALWAYS AS IDENTITY,
            action text NOT NULL CHECK (action IN ('Pause','Resume','Complete')),
            target text NOT NULL, fingerprint bytea NOT NULL,
            recorded_at timestamptz NOT NULL DEFAULT clock_timestamp(),
            PRIMARY KEY (installation,actor,id)
        );
        CREATE INDEX control_latest ON access.control_commands (installation,target,sequence DESC)
            WHERE action IN ('Pause','Resume');
        ALTER TABLE access.permission_commands ADD COLUMN defer_completion boolean NOT NULL DEFAULT false;

        -- The grant event owns one simulated call and its outstanding return.
        -- Only an isolation record or a final disposition releases its reservation.
        CREATE TABLE access.read_flights (
            intent_id uuid PRIMARY KEY REFERENCES access.permission_events,
            decision_id uuid UNIQUE NOT NULL REFERENCES access.read_audit,
            attempt_id uuid UNIQUE NOT NULL,
            started_at timestamptz NOT NULL DEFAULT clock_timestamp()
        );
        CREATE TABLE access.read_isolations (
            intent_id uuid PRIMARY KEY REFERENCES access.read_flights,
            reason text NOT NULL,
            isolated_at timestamptz NOT NULL DEFAULT clock_timestamp()
        );
        -- References to two derived fixture fragments. The service can only
        -- resolve these through the live view. Isolation removes both at once.
        CREATE TABLE access.read_fragments (
            intent_id uuid REFERENCES access.read_flights,
            kind text CHECK (kind IN ('Cache','Graph')),
            resource text NOT NULL, revision text NOT NULL,
            PRIMARY KEY(intent_id,kind)
        );
        CREATE VIEW access.live_fragments AS
            SELECT c.* FROM access.read_fragments c
            WHERE NOT EXISTS (SELECT FROM access.read_isolations i WHERE i.intent_id=c.intent_id)
              AND NOT EXISTS (SELECT FROM access.permission_dispatches d WHERE d.intent_id=c.intent_id);
        GRANT SELECT, INSERT ON access.control_commands, access.read_flights, access.read_isolations TO fixture_service;
        GRANT INSERT ON access.read_fragments TO fixture_service;
        GRANT SELECT ON access.live_fragments TO fixture_service;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP VIEW access.live_fragments;
        DROP TABLE access.read_fragments, access.read_isolations, access.read_flights, access.control_commands;
        ALTER TABLE access.permission_commands DROP COLUMN defer_completion;
        """);
}
