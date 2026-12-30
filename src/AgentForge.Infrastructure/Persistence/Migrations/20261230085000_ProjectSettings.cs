using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AgentForge.Infrastructure.Persistence.Migrations;

[DbContext(typeof(RunDatabase))]
[Migration("20261230085000_ProjectSettings")]
public sealed class ProjectSettings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE SCHEMA projects;
        CREATE SCHEMA connectors;
        CREATE TABLE projects.connections (
            installation uuid PRIMARY KEY REFERENCES public.installation(id),
            id text UNIQUE NOT NULL,
            revision int NOT NULL DEFAULT 1,
            credential_ref uuid
        );
        INSERT INTO projects.connections (installation, id) SELECT id, 'fictional' FROM public.installation;

        CREATE TABLE projects.projects (
            id text PRIMARY KEY,
            connection text NOT NULL REFERENCES projects.connections(id),
            name text NOT NULL,
            tracker_scope text UNIQUE NOT NULL,
            assignee text NOT NULL DEFAULT 'AssignedToMe',
            status text NOT NULL DEFAULT 'Open',
            revision int NOT NULL DEFAULT 1,
            reviewed_definitions text,
            checked_ref uuid,
            UNIQUE (connection,id)
        );
        INSERT INTO projects.projects (id,connection,name,tracker_scope) VALUES
            ('storefront','fictional','Storefront','STORE'), ('finance','fictional','Finance','FIN');
        CREATE TABLE projects.repositories (
            connection text NOT NULL REFERENCES projects.connections(id),
            id text NOT NULL, name text NOT NULL,
            PRIMARY KEY (connection,id)
        );
        INSERT INTO projects.repositories VALUES
            ('fictional','r1','Portal'), ('fictional','r2','Orders'),
            ('fictional','r3','Ledger'), ('fictional','r4','Common');
        CREATE TABLE projects.mappings (
            connection text NOT NULL, project text NOT NULL, repository text NOT NULL, target text NOT NULL,
            PRIMARY KEY (project,repository),
            FOREIGN KEY (connection,project) REFERENCES projects.projects(connection,id),
            FOREIGN KEY (connection,repository) REFERENCES projects.repositories(connection,id)
        );
        INSERT INTO projects.mappings VALUES
            ('fictional','storefront','r1','main'), ('fictional','storefront','r2','main'),
            ('fictional','storefront','r4','main'), ('fictional','finance','r3','main'),
            ('fictional','finance','r4','main');

        CREATE TABLE access.read_settings (
            project text NOT NULL REFERENCES projects.projects,
            agent text NOT NULL, definition_digest text NOT NULL, action text NOT NULL,
            policy text NOT NULL CHECK (policy IN ('Allow','Ask','Deny')),
            PRIMARY KEY (project,agent,action)
        );
        CREATE TABLE access.background_runs (
            run_id uuid PRIMARY KEY, project text NOT NULL REFERENCES projects.projects,
            reader text NOT NULL, definition_digest text NOT NULL
        );
        CREATE TABLE access.reader_attempts (
            attempt_id uuid PRIMARY KEY, run_id uuid NOT NULL REFERENCES access.background_runs,
            registered_at timestamptz NOT NULL DEFAULT clock_timestamp()
        );
        CREATE TABLE access.settings_audit (
            installation uuid NOT NULL REFERENCES public.installation,
            actor uuid NOT NULL REFERENCES access.operators(actor),
            operation text NOT NULL, request_id uuid NOT NULL,
            project text NOT NULL REFERENCES projects.projects,
            fingerprint bytea NOT NULL, revision text NOT NULL,
            recorded_at timestamptz NOT NULL DEFAULT clock_timestamp(),
            PRIMARY KEY (installation,actor,operation,request_id)
        );
        CREATE TABLE connectors.credentials (
            reference uuid PRIMARY KEY, sealed_value bytea NOT NULL
        );

        GRANT USAGE ON SCHEMA projects, connectors TO fixture_service;
        GRANT SELECT ON ALL TABLES IN SCHEMA projects TO fixture_service;
        GRANT UPDATE (revision,credential_ref) ON projects.connections TO fixture_service;
        GRANT UPDATE (revision,assignee,status,reviewed_definitions,checked_ref) ON projects.projects TO fixture_service;
        GRANT INSERT, DELETE ON projects.mappings TO fixture_service;
        GRANT SELECT, INSERT, DELETE ON access.read_settings, connectors.credentials TO fixture_service;
        GRANT SELECT, INSERT ON access.settings_audit, access.background_runs, access.reader_attempts TO fixture_service;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP TABLE access.reader_attempts, access.background_runs, access.settings_audit, access.read_settings;
        DROP TABLE projects.mappings, projects.repositories, projects.projects, projects.connections;
        DROP TABLE connectors.credentials;
        DROP SCHEMA projects, connectors;
        """);
}
