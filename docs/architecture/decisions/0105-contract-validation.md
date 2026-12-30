# ADR 0105 — Validation, correction and interoperability

**Status** — Accepted. Discussion decisions 179–184 apply to all [agent contracts](0100-assignment-contracts.md). Preserve [original artifacts](0043-artifact-compatibility.md) and their acceptance history.

## 179 — Validation order

Validate in layers. Check identity and execution purpose, schema, business consistency, artifact availability and evidence references. Recheck current authorization and relevant revisions when accepting. Return structured errors with field locations and safe explanations.

Deterministic checks catch contradictions. Delegate substantive judgments to the configured specialist or operator. No extra model call to judge every result. A valid schema alone cannot authorize a transition.

## 180 — Targeted correction

Bound output correction. Default to one targeted correction for malformed or contradictory results within existing retry, time and cost limits. Return the validation errors and preserve the rejected submission.

Use a new attempt under the same logical operation. Reuse verified artifacts. Never repeat edits or writes solely to repair a report. This consumes retry allowance, not a code rework cycle. Missing evidence needs retrieval or a wait. Changed requirements require reassessment. Exhaustion reports execution failure without a fabricated verdict.

## 181 — Schema compatibility

Version schemas per operation. Use major versions for changed meanings, new mandatory information or breaking changes. Use minor versions for optional additions with unchanged interpretation. Treat unknown decision values as incompatible.

Consumers declare supported versions. Preserve unknown optional data when safe. Permit only explicit, validated [conversions](0043-artifact-compatibility.md). Test old and new consumers before rollout and preserve original artifacts.

## 182 — Visibility

Enforce visibility at every handoff. Use access-controlled artifact references and small redacted summaries. Keep credentials, raw private prompts and sensitive payloads out of logs and workflow history. Preserve restrictions on derived evidence.

Recheck access on resume, replay, export and engine comparison. Withhold restricted material, describe permissible gaps and hold dependent steps when a required fact cannot be verified. An artifact ID grants no access.

## 183 — Engine interoperability

Use the same result contract for every engine. Native, Codex and Claude Code adapters translate runner-specific messages into canonical records. AgentForge assigns delivery or evaluation purpose and stores candidate outputs separately.

Require equivalent meaning across engines. Do not parse a verdict from prose or invent missing evidence. Surface unsupported capabilities. A comparison result cannot satisfy a delivery gate even if it is otherwise valid.

## 184 — Contract tests

Require contract tests before enabling a version. Store fictional valid, invalid and compatibility fixtures for every operation. Exercise producers and consumers through the application API with simulated adapters, then qualify each real adapter independently.

Cover direct delivery, optional gates, partial scans, duplicate and late messages, denied access, crash recovery, incompatible schemas and comparison isolation. Start with the read-only milestone. Keep implementation and external writes disabled there.

## Acceptance examples

| What arrives | Expected behavior |
| --- | --- |
| Finder receives two pages, then the next page times out | Preserve verified candidates and resume at the unprocessed page. Do not report a complete scan. |
| Direct implementation receives a selected ticket and sufficient repository context | Allow the configured path once its gates pass in an implementation-enabled milestone. No synthetic Analyzer result. |
| Analyzer returns `ReadyForImplementation` with a blocking question | Reject the contradiction and allow bounded correction. Never advance on that result. |
| QA runs a test and the observed total differs from the expected total | Record a completed verification with a failed check and route evidence for assessment. |
| QA cannot connect to its required test database | Record the missing prerequisite and wait for recovery. No defect finding based solely on the outage. |
| A PR request times out after submission | Hold the action as uncertain and reconcile through the ledger before considering a retry. |

Exact JSON property names, generated classes and provider-specific mappings can be settled during implementation. See [prompt composition](0107-prompt-composition.md) and [console behavior](../overview.md#administration-console-and-operator-experience) for presentation and interaction decisions. Check compatibility with stored data and active workflows during [platform upgrades](0124-platform-upgrades.md).
