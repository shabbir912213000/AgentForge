# ADR 0126 — Read-only pilot and build order

**Status** — Accepted. Discussion decisions 305–310. [ADR 0144](0144-first-milestone-scope.md) reduces the scope, adds an early Analyzer trial and moves S7 out of the milestone. The build order below reflects that change.

**Later amendments**

- [0134 A37](0134-architecture-audit-resolutions.md#361--milestone-evidence-and-autonomous-development) · Also test project isolation, independent Analyzer execution, visible storage health and a portable restore. [ADR 0144](0144-first-milestone-scope.md) moves the rest to follow-up work.
- [0134 A38](0134-architecture-audit-resolutions.md#361--milestone-evidence-and-autonomous-development) · M1 needs the local suite, one authorized live tracker and repository path and one qualified native Analyzer. Declare each later milestone's evidence before starting it.

Build a usable operator journey in seven testable slices and one early trial. A slice takes a request from an operator or system trigger to an observable result. The S1–S8 labels describe the build order within the first milestone (M1), covering phases 1–5 of the [delivery roadmap](../../../AgentForge-Handoff.md#delivery-roadmap). They are independent of the stages of a ticket workflow.

## 305 — Pilot outcome

Deliver one read-only pilot from discovery through analysis. Start with an operator configuring a project and finish with an evidence-backed decision, a durable wait or an explicit execution failure.

The operator can inspect and challenge an analysis before trusting implementation. Build the minimum required screen or control with each slice. Skip a separate console-only release.

## 306 — Enforced read-only boundary

Make the milestone boundary enforceable. Register read operations only for tracker, Git and documents. Exclude implementation, shell execution against repositories, publication and external write handlers from this release.

Exercise denial through the API, direct console controls, workflow and adapter. Permit internal records, local drafts, schedules, backups and authorized hosted inference. A ready result stops in the console even if a workflow requests automatic implementation.

## 307 — Initial agents

Start with one assigned-ticket delivery path. Use Issue Finder and the optional Implementation Analyzer. The Ticket Readiness demonstration is [follow-up F3](0144-first-milestone-scope.md#follow-up-work).

Keep [the two assessment roles](0101-discovery-and-assessment-contracts.md) independent. Prove the Analyzer can run with no readiness report. Issue Finder and Implementer remain the only core delivery roles in the full product.

## 308 — Seed configuration

Use a simple first configuration without hard-coding it. Seed one fictional project, a Standard workflow and two linked repositories. Seed a second project on the same connection to test [project isolation](0136-project-scoped-access.md). Schedules arrive with [follow-up F1](0144-first-milestone-scope.md#follow-up-work).

Prove routing, deduplication, project scoping and multiple targets early. Add Bug and Emergency definitions through configuration. Defer open-ended dynamic routing until predefined execution is reliable.

## 309 — Direct administration and chat timing

The first milestone includes setup, sign-in, Operations, Inbox, access controls, evidence, costs and run interventions through direct console controls and the Administration API. Define agents in versioned configuration files. Drafts, isolated comparisons and activation in the console arrive with [follow-up F4](0144-first-milestone-scope.md#follow-up-work). Keep administration usable without model access.

Defer interactive administration chat until the analysis, implementation, QA and review path has been demonstrated end to end and both the Orchestrator and the Administration Agent have passed the [qualification checks](0133-delivery-milestones.md#chat-qualification). Neither the chat interface nor an operational Administration Agent is a prerequisite for the pilot. This changes the release timing in decisions 186, 187, 225, 228 and 256. The [chat interaction and approval rules](0113-administration-chat.md) still apply when enabled.

## 310 — Qualification evidence

Publish separate evidence for local acceptance and live qualification. A credential-free scenario proves product behavior against simulations. A supervised pilot proves actual provider access, model behavior and cost.

A missing account blocks its live qualification only. Label every integration simulated, verified, failed or untested. A simulated pass never certifies a real connector. Track remaining gaps before expanding automation.

## Build order

| Slice | Actor, handoff and visible result | Depends on | Acceptance demonstration |
| --- | --- | --- | --- |
| S1. Recoverable run | Operator → API → PostgreSQL → Temporal → worker → console | Fresh local setup | Start a fictional run, wait, restart the worker and resume exactly once. Preserve history after a duplicate submission. |
| Analyzer trial | Operator → throwaway script → live model → results for the operator to read | S1 | Run [8 to 12 fictional cases](0144-first-milestone-scope.md#381--analyzer-trial-after-s1). Decide whether to continue, revise or stop before S3. |
| S2. Authorized read | Operator signs in and configures an agent → Gateway evaluates an operation → simulated adapter returns evidence or an actionable denial | S1 | Test Allow, Ask, Deny, expiration and recovery. Denied reads never reach an adapter. Hold a read into a second project. Refuse API requests [without a session](0140-console-session.md), including from a container. Confirm the audit and redacted telemetry. |
| S3. Discovery | Manual trigger → Orchestrator → Issue Finder → Operations | S2 and the Analyzer trial | Find five tickets, explain two exclusions, deduplicate repeated and simultaneous manual starts and preserve partial scan state on failure. |
| S4. Evidence | Orchestrator supplies ticket context → Knowledge module and authorized adapters resolve repositories and revisions → evidence view | S3 | Trace a requirement across two repositories. Change one baseline. Invalidate only affected evidence and show denied or missing sources. |
| S5. Analysis | Orchestrator reserves capacity → native Analyzer → validator → accepted result and cost | S4 | Run three attempts concurrently. Exercise all four verdicts, the [adversarial fixtures](0137-untrusted-content.md#367--adversarial-benchmark-cases), an invalid response and an execution failure. Stop heartbeats and confirm that no second attempt starts. Never start implementation. |
| S6. Intervention | Clarification wait → operator answers in Inbox → refreshed sources → Orchestrator requests reassessment | S5 | Restart during a wait. Verify capacity was released during the wait, record the operator's answer, preserve prior evidence and reject a late result. Show that a tracker comment alone does not settle the question. |
| S7. Agent administration, moved to follow-up F4 | Operator → direct console controls → Administration API → isolated evaluation | S2, S5 | Create and validate a draft, start an authorized comparison, reconnect and inspect its receipt and cost. A trial cannot advance delivery. Verify configuration remains usable without a model connection. |
| S8. Pilot qualification | Operator → one real tracker, repository and model → evidence, quality and recovery report | S3–S6 | Restore the simulated waiting workflow from backup first. Then demonstrate a permitted live read and a qualified analysis. Report tested connections, costs, known gaps and recovery results. |

Build adapter contract tests and the benchmark corpus alongside these slices. Start qualifying individual connectors after S2 as their contracts stabilize. A model call using real project evidence must wait for data-policy and budget checks. S8 is the final combined demonstration.

```mermaid
flowchart TD
    S1[S1 Recoverable run] --> T[Live Analyzer trial on fictional cases]
    S1 --> S2[S2 Authorized read]
    T --> D{Operator decides whether to continue}
    D -->|Continue| S3[S3 Manual discovery]
    D -->|Revise| T
    D -->|Stop| R[Reconsider the Analyzer's role]
    S2 --> S3
    S3 --> S4[S4 Evidence]
    S4 --> S5[S5 Analysis]
    S5 --> S6[S6 Operator answers]
    S6 --> S8[S8 Restore, then live qualification]
    S8 -.-> F[Follow-ups F1–F5 when needed]
```

## First development item

**Start and resume a fictional run through the application API.** The operator can submit a request, retrieve its receipt, observe a durable wait, restart a worker and complete the run once. Repeating either command yields the same recorded outcome. Include a minimal console status view and one API acceptance test. Exclude trackers, Git providers and model credentials from this first change.

Estimate the remaining slices after S1 provides evidence about local startup, test duration and development effort.
