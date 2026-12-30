# ADR 0013 — The Implementer assesses each review finding

**Status** — Accepted. [ADR 0014](0014-human-arbitration.md) covers unresolved disagreements.

**Later amendments**

- [0134 A16](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · A standalone review ends with a report to the operator. A correction needs an authorized delivery assignment.

## Decision

The Implementer independently assesses every review and QA finding against the reviewed revision, requirements and available evidence. Severity can help prioritize investigation. It never determines agreement or excuses an unanswered finding.

For each finding, the Implementer returns its assessment to AgentForge alongside the finding reference and reviewed revision. The operator can inspect both the original claim and the response.

- **Agree.** Explain the issue, make the authorized correction and link the resulting revision and verification evidence. If the correction requires more access or scope, report the obstacle and keep the finding open.
- **Disagree.** Explain why the claim or proposed fix is incorrect. Cite relevant code, requirements, test results or a counterexample. Leave the disputed behavior unchanged pending resolution.

An Implementer can agree with a defect and disagree with the proposed remedy. In that case, explain the alternative, fix the defect and verify the behavior. If evidence is insufficient to decide, identify what is missing and keep the finding open.

Compatible fixes can share a [rework batch](0007-evidence-and-rework.md). Each finding retains its own response. Changed code requires fresh verification. Recording a response in AgentForge grants no permission to post it externally.

## Example

1. The reviewer reports two findings on revision R7. The last export page is missing and the reviewer believes the export ignores the account filter.
2. The Implementer reproduces the missing page, corrects the loop in R8 and adds a regression test. For the second finding it cites the filter applied before pagination and supplies a test showing another account's orders are excluded.
3. AgentForge records both responses. R8 needs fresh verification. The Orchestrator returns the disputed account filter finding to the Review Agent for reassessment.

## Consequences

An incorrect finding can be challenged without losing the original evidence. Assessing every finding adds work, particularly on large reviews. Batching fixes limits repeated implementation and verification.
