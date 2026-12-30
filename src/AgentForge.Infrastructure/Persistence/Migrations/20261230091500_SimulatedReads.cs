using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AgentForge.Infrastructure.Persistence.Migrations;

[DbContext(typeof(RunDatabase))]
[Migration("20261230091500_SimulatedReads")]
public sealed class SimulatedReads : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        -- A simulation has one attempt. It cannot address a live reader assignment.
        CREATE TABLE access.simulations (
            installation uuid NOT NULL REFERENCES public.installation(id),
            actor uuid NOT NULL REFERENCES access.operators(actor),
            request_id uuid NOT NULL,
            fingerprint bytea NOT NULL,
            session_id uuid NOT NULL,
            run_id uuid PRIMARY KEY,
            attempt_id uuid NOT NULL UNIQUE,
            project text NOT NULL REFERENCES projects.projects,
            reader text NOT NULL,
            definition_digest text NOT NULL,
            revision text NOT NULL,
            expires_at timestamptz NOT NULL,
            UNIQUE (installation,actor,request_id)
        );
        CREATE TABLE access.read_audit (
            id uuid PRIMARY KEY,
            installation uuid NOT NULL REFERENCES public.installation(id),
            actor uuid NOT NULL REFERENCES access.operators(actor),
            attempt_id uuid REFERENCES access.simulations(attempt_id),
            connection text NOT NULL,
            credential_ref uuid,
            revision text NOT NULL,
            operation text,
            action text NOT NULL,
            route text NOT NULL,
            target_project text,
            resource text,
            resource_revision text,
            outcome text NOT NULL CHECK (outcome IN ('Allow','Ask','Deny')),
            reason text NOT NULL,
            trace_id text NOT NULL,
            recorded_at timestamptz NOT NULL DEFAULT clock_timestamp()
        );
        -- Written only at the simulator entry point. No payloads or credentials.
        CREATE TABLE connectors.simulated_calls (
            decision_id uuid PRIMARY KEY REFERENCES access.read_audit(id) DEFERRABLE INITIALLY DEFERRED,
            route text NOT NULL,
            called_at timestamptz NOT NULL DEFAULT clock_timestamp()
        );
        GRANT SELECT, INSERT ON access.simulations, access.read_audit, connectors.simulated_calls TO fixture_service;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP TABLE connectors.simulated_calls, access.read_audit, access.simulations;
        """);
}
