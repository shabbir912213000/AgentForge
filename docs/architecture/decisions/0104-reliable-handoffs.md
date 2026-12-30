# ADR 0104 — Reliable dispatch and batched rework

**Status** — Accepted. Discussion decisions 177–178 extend [controlled acceptance](0041-controlled-result-acceptance.md) and [ticket rework limits](0016-rework-limits.md).

**Later amendments**

- [0134 A01](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Use one stable workflow ID per run. Scope command keys to the installation, actor and operation. A delivery acknowledgement does not close a command. Reconcile it until applied, rejected or superseded.

## 177 — Transactional outbox

Persist consequential messages before dispatch. For a message that starts [outside a workflow](0141-activity-retries.md#375--what-the-outbox-carries), such as an API command, record it in the same PostgreSQL transaction as the decision that produced it. Use this outbox to deliver it to Temporal. Inside a workflow, a repeatable activity returns the recorded decision and Temporal schedules the next step. Deduplicate at receipt with stable message IDs. Link replies to requests. Order state changes within an operation and reconcile missing transitions. Coalesce disposable progress updates.

Temporal coordinates durable waits and retries. Keep large bodies in AgentForge storage. Retries can redeliver messages without duplicating work. Reject late responses from superseded attempts. External writes still require their own ledger.

## 178 — Rework across sources

Send one rework package with individually traceable items. Group compatible pending changes and findings at dispatch. Include reviewed revisions, original claims, cause, evidence, due checks and links to earlier responses.

The Implementer answers each finding, separating agreement with a defect from agreement with its remedy. For mixed corrections, count one [shared cycle](0016-rework-limits.md) per batch and one per source that triggers a correction. New requirements, disputes and infrastructure failures alone consume no cycles. Recheck disputes and send persistent disagreements to human arbitration. Later arrivals form a later batch.

## Recovery and counting

1. The Implementer assesses two Review findings, a QA defect and a newly confirmed requirement. The eligible corrections can share one batch. A disagreement alone does not trigger a correction.
2. Before starting, AgentForge checks the shared limit and each contributing source's allowance. Corrections from Review and QA together consume one Review cycle, one QA cycle and one shared cycle. The requirement adds no cycle. If a limit prevents a correction, follow [operator intervention](0017-operator-intervention.md).
3. AgentForge records the batch and the decision to dispatch it atomically. If the activity's reply is lost, repeating it returns the same batch and decision. An operator command that arrives through the outbox is likewise delivered again under the same message ID. Neither case consumes a second cycle.
4. The Implementer links each response to the correction and verification evidence or supplies its disagreement and rationale. All affected checks follow the current revision.

The outbox requires a delivery worker and visibility into pending messages. It closes the gap between a committed decision and Temporal notification without adding a separate message broker. Reconcile uncertain provider writes through the [External Operation Ledger](0042-external-operation-ledger.md).
