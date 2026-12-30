# ADR 0103 — Messages, outcomes and active work

**Status** — Accepted. Discussion decisions 173–176 apply to native and [external execution](0093-runner-communication.md). The [Orchestrator](0028-centralized-orchestration.md) owns routing.

## 173 — Message types

Use a small typed message set. Start with assignment, progress, request, response, control, final result and execution failure. Route messages through AgentForge. Use the runtime for tools and the Orchestrator for workflow decisions.

A request for another specialist specifies the evidence or assessment needed. The Orchestrator decides who may provide it. An adapter translates runner events into these types. A progress message, checkpoint or partial output never advances a workflow.

## 174 — Independent result dimensions

Separate execution, verdict, acceptance and progression. The runtime records execution success or failure, the agent supplies its domain verdict, AgentForge records acceptance, and the Orchestrator applies the workflow rule.

A completed QA attempt can validly report failed tests. A crashed QA process supplies no passing verdict. A valid accepted Analyzer result can still cause a wait. Avoid a single ambiguous success flag.

| Scenario | Execution | Agent verdict | Acceptance | Progression |
| --- | --- | --- | --- | --- |
| Material unanswered question | Completed | `NeedsClarification` | Accepted | Wait for an answer |
| QA reports a reproducible defect | Completed | Failed check | Accepted | Route for assessment |
| QA process crashes | Failed | None | No result | Recover |
| Analysis references superseded inputs | Completed | `ReadyForImplementation` | Stale | Reassess |
| Current analysis identifies work in the read-only milestone | Completed | `ReadyForImplementation` | Accepted | Stop at the console |

## 175 — Requests and responses

Use correlated requests for missing information and permission. Give each request an ID, type, scope, blocking impact, exact action or question, evidence already checked and expected response. Link partial answers and superseding evidence to the affected items.

Keep business clarification, permission, environment and arbitration waits distinct. Apply the existing single ticket clarification item and permission batching. The [72-hour timeout](0073-permission-request-timeout.md) belongs to permission requests. Resume after rechecking scope and freshness.

## 176 — Control messages

Use explicit control messages for active work. Send updates with the affected revision, reason and requested action. Require an acknowledgement that distinguishes receipt, safe pause, refusal or completion.

Receipt alone never releases capacity. Keep original requirements immutable. Queue minor confirmed changes for follow-up. If a runner cannot apply a required update safely, checkpoint and resume or replace it under [safe handoff rules](0091-execution-method-selection.md).

Control messages cover pause, resume, cancel, force cancel, assessed requirement changes, context updates and permission changes. Apply revocations immediately. Recheck current authority before acting on a response. Preserve [cancellation semantics](0024-run-cancellation.md) even when a runner loses contact.

## Example — a question survives a restart

```mermaid
sequenceDiagram
    participant O as Orchestrator
    participant A as Analyzer
    participant F as AgentForge
    participant T as Temporal
    O->>A: Assess ticket revision 7 against source revision S1
    A->>F: NeedsClarification with question Q1 and evidence
    F->>F: Validate and record acceptance plus wait decision
    F->>T: Wait for Q1 and release worker once safely stopped
    A-->>F: Duplicate submission after lost acknowledgement
    F-->>A: Return the recorded outcome
    Note over F,T: Worker restarts and the same wait remains
    F->>O: Confirmed answer with refreshed evidence
    O->>A: New assessment linked to the prior operation
    A->>F: ReadyForImplementation with coverage and changes
    F->>F: Recheck current evidence and stop at read-only boundary
```

A comparison engine may report `ReadyForImplementation` while Q1 remains open. The operator can inspect that result. The delivery workflow continues to wait for a confirmed answer or authorized reassessment.
