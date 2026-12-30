# ADR 0136 — Agent grants stay inside the run's project

**Status** — Accepted. Discussion decisions 364–365. This replaces the cross-project reach in [ADR 0070](0070-connected-resource-scope.md) and removes its conflict with the isolated project grants in [ADR 0134](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification).

## 364 — Default reach

The operator still sets Allow, Ask or Deny once per [registered agent](0068-individual-agent-permissions.md) and action. At run time that setting reaches only the resources mapped to the **run's project**. No per-agent resource list is needed.

The project catalog defines the boundary. It maps repositories, tracker scopes and document spaces. A [repository can belong to several projects](0063-repository-scope-and-targets.md#73--identify-repositories-consistently). A newly connected resource is reachable once someone maps it to a project.

The Access Gateway takes the project from the trusted run record, never from the agent's request. Apply the same check to searches, cached evidence and [knowledge graph results](0066-knowledge-access-and-retention.md). [Background reads](0134-architecture-audit-resolutions.md#354--authority-and-intervention) also run for one named project.

## 365 — Crossing into another project

A request for a resource outside the run's project becomes an **Ask**, even when the agent's setting is Allow. Deny still denies. Show the operator both projects, the named resource and why the agent wants it.

| Response | Effect |
| --- | --- |
| Allow once | Permit the selected operation under the ordinary validity rules. |
| Allow for this run | For reads only, permit the named resources until the run ends. |
| Deny | Refuse and let the agent reassess. |

**Always allow** is unavailable here. If a project regularly needs the resource, the operator maps it to that project. The mapping then appears in the catalog and applies the project's own settings.

## Example

1. A ticket in the storefront project asks the Analyzer to compare its export with a file in the payroll repository. Only the payroll project maps that repository.
2. The Gateway holds the read and asks the operator. No payroll content reaches the model.
3. The operator denies it. The Analyzer continues with storefront evidence and records the gap.
4. Another ticket needs a shared library used by both projects. The operator maps the library to the storefront project. Later runs read it without asking.

## Verification

Use two fictional projects on the same connection from S2. Test a direct read, a search, a cached result and a graph neighbor across the boundary. Confirm that a denied read never reaches an adapter and that the response reveals no content from the other project.

## Trade-off

Shared repositories need a mapping in each project that uses them. An injected instruction in one ticket can no longer use a broad grant to read another project.
