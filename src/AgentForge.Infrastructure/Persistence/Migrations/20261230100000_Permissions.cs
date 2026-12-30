using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AgentForge.Infrastructure.Persistence.Migrations;

[DbContext(typeof(RunDatabase))]
[Migration("20261230100000_Permissions")]
public sealed class Permissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        -- The original Ask audit is the immutable operation, including its target and revision.
        CREATE TABLE access.permission_requests (
            id uuid PRIMARY KEY REFERENCES access.read_audit,
            run_id uuid NOT NULL REFERENCES access.simulations,
            operation text NOT NULL, resource text NOT NULL,
            deadline timestamptz NOT NULL,
            UNIQUE (run_id,operation,resource)
        );
        CREATE TABLE access.permission_commands (
            installation uuid NOT NULL REFERENCES public.installation,
            actor uuid NOT NULL REFERENCES access.operators(actor),
            id uuid NOT NULL, fingerprint bytea NOT NULL, receipt jsonb NOT NULL,
            recorded_at timestamptz NOT NULL DEFAULT clock_timestamp(),
            PRIMARY KEY (installation,actor,id)
        );
        CREATE TABLE access.simulation_ends (
            run_id uuid PRIMARY KEY REFERENCES access.simulations,
            actor uuid NOT NULL REFERENCES access.operators(actor), command_id uuid NOT NULL,
            ended_at timestamptz NOT NULL DEFAULT clock_timestamp()
        );
        CREATE TABLE access.permission_events (
            id uuid PRIMARY KEY, request_id uuid NOT NULL REFERENCES access.permission_requests,
            sequence bigint GENERATED ALWAYS AS IDENTITY,
            state text NOT NULL CHECK (state IN ('Pending','Granted','Expired','Denied','Ended','Revoked','Elapsed','Stale')),
            choice text NOT NULL, recorded_at timestamptz NOT NULL, valid_until timestamptz,
            command_id uuid, source uuid REFERENCES access.permission_events,
            UNIQUE (request_id,sequence)
        );
        CREATE UNIQUE INDEX permission_one_timeout ON access.permission_events(request_id) WHERE state='Expired';
        CREATE TABLE access.permission_dispatches (
            intent_id uuid PRIMARY KEY REFERENCES access.permission_events,
            request_id uuid NOT NULL REFERENCES access.permission_requests,
            outcome text NOT NULL, reason text NOT NULL,
            decision_id uuid UNIQUE REFERENCES access.read_audit,
            attempt_id uuid UNIQUE, recorded_at timestamptz NOT NULL DEFAULT clock_timestamp()
        );
        -- Only a reviewed Ask -> Allow promotion can bridge two settings revisions.
        -- No other settings edit can silently rebind pending operations.
        CREATE TABLE access.permission_promotions (
            previous text PRIMARY KEY, revision text UNIQUE NOT NULL
        );
        GRANT SELECT, INSERT ON access.permission_requests, access.permission_commands,
            access.permission_events, access.permission_dispatches, access.simulation_ends,
            access.permission_promotions TO fixture_service;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP TABLE access.permission_promotions, access.permission_dispatches, access.permission_events,
            access.simulation_ends, access.permission_commands, access.permission_requests;
        """);
}
