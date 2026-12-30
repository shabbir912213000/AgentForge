using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AgentForge.Infrastructure.Persistence.Migrations;

// Access owns these private tables. Services can only invoke the three session
// operations. Keep them out of the application change tracker and its diagnostics.
[DbContext(typeof(RunDatabase))]
[Migration("20261230071400_LocalOperator")]
public sealed class LocalOperator : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE SCHEMA access;
        CREATE TABLE access.operators (
            installation uuid PRIMARY KEY REFERENCES public.installation(id),
            host_account bytea NOT NULL,
            actor uuid NOT NULL UNIQUE DEFAULT gen_random_uuid()
        );
        CREATE TABLE access.codes (
            installation uuid NOT NULL REFERENCES access.operators,
            digest bytea PRIMARY KEY,
            expires_at timestamptz NOT NULL
        );
        CREATE TABLE access.sessions (
            installation uuid NOT NULL REFERENCES access.operators,
            digest bytea PRIMARY KEY,
            id uuid NOT NULL UNIQUE DEFAULT gen_random_uuid(),
            origin text NOT NULL,
            expires_at timestamptz NOT NULL
        );

        CREATE FUNCTION access.exchange(installation_id uuid, code_hash bytea, session_hash bytea,
                                        browser_origin text, lifetime interval)
        RETURNS timestamptz LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $$
        DECLARE deadline timestamptz;
        BEGIN
            -- Serialize with revoke-all, including an exchange already in progress.
            PERFORM 1 FROM access.operators WHERE installation = installation_id FOR SHARE;
            DELETE FROM access.codes WHERE installation = installation_id
                AND digest = code_hash AND expires_at > clock_timestamp();
            IF NOT FOUND THEN RETURN NULL; END IF;
            deadline := clock_timestamp() + lifetime;
            INSERT INTO access.sessions (installation, digest, origin, expires_at)
                VALUES (installation_id, session_hash, browser_origin, deadline);
            RETURN deadline;
        END $$;

        CREATE FUNCTION access.authorize(installation_id uuid, session_hash bytea, browser_origin text)
        RETURNS TABLE(actor uuid, id uuid, expires_at timestamptz)
        LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $$
            SELECT o.actor, s.id, s.expires_at FROM access.sessions s
            JOIN access.operators o USING (installation)
            WHERE s.installation = installation_id AND s.digest = session_hash
                AND s.origin = browser_origin AND s.expires_at > clock_timestamp()
        $$;

        CREATE FUNCTION access.sign_out(installation_id uuid, session_hash bytea)
        RETURNS void LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $$
            DELETE FROM access.sessions WHERE installation = installation_id AND digest = session_hash
        $$;

        REVOKE EXECUTE ON ALL FUNCTIONS IN SCHEMA access FROM PUBLIC;
        GRANT USAGE ON SCHEMA access TO fixture_service;
        GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA access TO fixture_service;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP FUNCTION access.exchange, access.authorize, access.sign_out;
        DROP TABLE access.sessions, access.codes, access.operators;
        DROP SCHEMA access;
        """);
}
