# S1.1 review

Reviewed the uncommitted [fictional run](fictional-run.md) against [the backlog](backlog/foundation.md#s11--start-inspect-and-resume-a-fictional-run-once) and the accepted ADRs. The original candidate fingerprint began with `5F082001`. See the [verification record](s1-evidence.md) for the revised candidate. No tracker, model, sign-in or later delivery functionality is part of this review.

## Standards

| Finding | Correction |
| --- | --- |
| A helper test would pass even if a workflow silently used Temporal's default retries. [ADR 0141](architecture/decisions/0141-activity-retries.md) | [Intercept scheduling](../src/AgentForge.Infrastructure/Temporal/RetryGuard.cs) for local and regular activities. Limit the repeatable decision activity to three attempts and other activities to one. Exercise missing and excessive retries and inspect actual scheduled history. |
| The generated API omitted the mandatory command header and common failures. [ADR 0129](architecture/decisions/0129-operator-api.md) | Declare the header, its required value and error responses in the API. Regenerate the OpenAPI document and client. Use typed headers on each mutation. |
| A persistence method inferred intent from nullable arguments and enforced business policy. [ADR 0127](architecture/decisions/0127-solution-structure.md) | [Runs](../src/AgentForge.Modules/Runs/RunCommands.cs) now validates typed commands, fingerprints payloads and evaluates duplicate and resume policy. The store owns transactions, row locks and persistence. The run still decides when to wait and complete. |
| Diagnostic spans were discarded. [ADR 0132](architecture/decisions/0132-acceptance-testing.md) | A local processor exports selected fields to structured logs. Check API, delivery, dispatch and activity logs against the same operation. Reject leakage of a test label, key or password. |
| Chained failure injection masked whether either recovery worked independently. [S1.1 acceptance step 2](backlog/foundation.md#s11--start-inspect-and-resume-a-fictional-run-once) | Exercise each crash on a separate run. Separate test phases and split the console's request handling from rendering. |

## Spec

| Finding | Correction |
| --- | --- |
| The most serious failure was a lost start acknowledgement followed by expired history. A second start could succeed after Temporal forgot the first one. [ADR 0134 A01](architecture/decisions/0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) | Record the dispatch attempt before sending. Reconcile using the original workflow and execution IDs. Reject uncertain missing history. A crash immediately before sending can now fail a run conservatively. It will require a new operator intent. |
| The host launcher read all credentials and maintenance could overlap the API. [ADR 0145](architecture/decisions/0145-pilot-delivery.md) | Separate the service environment file, clear credentials after use, reject service-mode management and lock against both services. Hybrid debugging trusts the developer account. Full Compose does not mount host credentials into either service. |
| The retry test inspected the options factory alone. [Acceptance step 5](backlog/foundation.md#s11--start-inspect-and-resume-a-fictional-run-once) | Enforce the policy on the actual scheduling path and verify recorded activity attempts. |
| The operation was not visible across the four execution boundaries. [ADR 0132 §346](architecture/decisions/0132-acceptance-testing.md#346--observability) | Verify operation and run correlation in local service logs. |
| Tests reused persistent storage, measured a populated startup and left reset untested. [ADR 0132 §342](architecture/decisions/0132-acceptance-testing.md#342--backend-dependencies) | Give the suite a disposable Compose installation, and exercise upgrade, marker changes and safe reset in a separate PostgreSQL Testcontainer. |
| The client depended on an undocumented header. [ADR 0129 §324](architecture/decisions/0129-operator-api.md#324--contract-generation) | Make the generated contract describe the command requirements and test denied requests. |
| The browser reloaded without a real worker restart and received an uninterrupted resume response. [Acceptance steps 2–4](backlog/foundation.md#s11--start-inspect-and-resume-a-fictional-run-once) | Restart during the browser wait, confirm worker ownership, drop both command responses and check the two original outcomes. Competing resumes also race through the API. |
| Eligibility was split between the API and infrastructure. [ADR 0129 §323](architecture/decisions/0129-operator-api.md#323--endpoint-organization) | The application module owns command rules. Temporal schedules the persisted progression decisions. |

The review identified five standards findings and eight specification findings, with overlap across the two reviews. The largest risks were missing retry enforcement and duplicate execution after history expiry respectively.
