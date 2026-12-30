# ADR 0127 — Solution structure and local development

**Status** — Accepted. Discussion decisions 311–316.

**Later amendments**

- [0134 A35](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Projects owns mappings, Knowledge owns derived claims, Runs coordinates acceptance and Access owns grants. Test these boundaries.
- [0145 D384](0145-pilot-delivery.md#384--host-management-commands) · Run management commands in a separate host process built from the API project.

Retain the [modular monolith](../overview.md#agreed-boundaries) with .NET 10, C# 14, ASP.NET Core, isolated workers, React and TypeScript. Keep the first build small enough to debug a complete request across process and storage boundaries.

## 311 — Production projects

Start with four production .NET projects for the API, worker, application modules and infrastructure, plus one console package. The API project also builds the host management CLI. M2 adds a fifth for the [sandbox supervisor](0139-sandbox-supervisor.md), which must run separately from the worker. Split a module into a project only for a demonstrated boundary.

This keeps the solution small. Architecture tests enforce dependency direction. API and worker compose modules and adapters. Business logic references neither host, Temporal nor provider SDKs.

## 312 — Vertical slices

Organize by capability and operation. Start with Projects, Access, Runs and Discovery. Introduce Evidence, Analysis, Models and Administration when used.

Each operation owns its request, validation, handler, response and tests. Expose explicit module interfaces. Keep shared types limited to stable identifiers, revisions, time and common result semantics. Avoid empty projects for future agents.

## 313 — Application services

Use ordinary application services and explicit handlers. Keep domain decisions deterministic, dependency injection at host boundaries and provider behavior behind adapter contracts.

Start with direct calls inside the application and the accepted durable outbox across process boundaries. Add a mediator, separate message broker or generic persistence layer only for measured need.

## 314 — Development environments

Offer two development paths. Full Compose for reproducible acceptance and a hybrid mode with infrastructure in containers and locally debuggable API, worker and Vite console.

Both paths share migrations, fixture definitions and behavior. A checkout must never start two worker sets against the same development installation accidentally. Keep local data separate from live profiles.

## 315 — Dependency management

Pin the toolchain and dependencies. Use a .NET SDK selection file, central package versions, locked restores, a declared Node version and npm lockfile, plus pinned container images.

Make clean builds reproducible. Check formatting, nullable annotations, analyzers, TypeScript strict mode and linting in CI. Handle dependency updates in reviewable changes.

## 316 — Fictional data

Provide a credential-free demo profile and a repeatable reset for fictional data. Separate development secrets from committed settings. Validate required configuration on startup.

Show the active profile and installation identity. Refuse a fixture reset against a live store. Unavailable optional providers disable only their features. A fresh clone can run S1 without any paid providers.

## Repository layout

```text
AgentForge.slnx
src/
  AgentForge.Api/
  AgentForge.Worker/
  AgentForge.Modules/
    Runs/
      StartRun/
      GetRun/
    Discovery/
  AgentForge.Infrastructure/
    Persistence/
    Temporal/
    Adapters/
  AgentForge.Supervisor/   # added in M2
  console/
contracts/
  agents/
tests/
  AgentForge.UnitTests/
  AgentForge.IntegrationTests/
  AgentForge.ArchitectureTests/
  fixtures/
deploy/
  compose/
docs/
```

Add folders as slices need them. Keep Vitest and Playwright tests with the console. Keep API descriptions generated from the HTTP endpoints separate from versioned agent result schemas. Preserve provider neutrality in every shared contract.
