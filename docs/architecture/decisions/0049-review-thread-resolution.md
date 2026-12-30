# ADR 0049 — Resolving human review threads

**Status** — Accepted. Option C is the default per workflow. Replying and resolving require separate permissions.

**Later amendments**

- [0134 A12](0134-architecture-audit-resolutions.md#357--publication-safety) · Before publishing, screen all outgoing commits, files and text against source restrictions and the destination audience. Hold if disclosure scope is unknown.
- [0134 A20](0134-architecture-audit-resolutions.md#357--publication-safety) · Match incoming comments against AgentForge's own writes before treating them as human. Assess later human edits separately.
- [0134 A24](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · The implementation batch cutoff is accepted. Reject a required Analyzer gate that has no producer. Only the PR Agent publishes.

## Decision

The workflow controls how the [PR Agent](0040-unified-pr-agent.md) follows up on [human PR feedback](0048-human-pr-feedback.md). The Implementer supplies its assessment, proposed response and supporting evidence. The Orchestrator routes these to the PR Agent, which decides what to do on the current thread under the configured policy.

| Policy | Behavior |
| --- | --- |
| A — Reviewer-controlled resolution | Reply with the outcome and leave resolution to the reviewer. |
| B — Automatic resolution | Reply and resolve addressed findings once the correction is verified and published. |
| C — Context-aware resolution (default) | Use the discussion and evidence for each thread to decide whether to resolve it. |

### Default behavior

| Situation | PR Agent action, subject to authorization |
| --- | --- |
| Agreed defect fixed or requested refactoring completed, verified and published | Reply with the revision and verification evidence, then resolve. |
| Reviewer asks a question | Reply with the explanation and leave open. |
| Implementer disagrees | Reply with the justification and leave open. |
| PR Agent publishes an alternative the Implementer prepared | Explain the alternative and leave open for the reviewer. |
| Requirement change or disagreement still under discussion | Leave open pending a decision. |
| Reviewer explicitly asks to check the fix again | Leave open for the reviewer even after publication. |
| Verification or publication pending | Wait for the missing evidence and reassess. |

Assess the entire thread. A remaining question, dispute or request for another look keeps it open even if the underlying defect is fixed. Resolving a thread grants no PR approval or merge authority.

## Permissions and failure behavior

Expose **Reply to review threads** and **Resolve review threads** separately in the configuration panel. A policy selects intended actions. The Access Gateway checks the corresponding permission and required approvals for each write. Reply permission alone allows an explanation while leaving the thread open. Resolution permission cannot authorize posting a reply. If the PR Agent is inactive, retain the assessment for the operator and perform neither write.

Before acting, refresh the PR revision and thread. Reassess changed evidence and skip a resolution already performed by the reviewer. If the current state cannot be confirmed, hold the affected action. Record replies and resolutions separately in the [External Operation Ledger](0042-external-operation-ledger.md). Reconcile uncertain outcomes before retrying so a failed resolution never duplicates a successful reply.

## Example — one fix, two threads

1. Two reviewers report the same missing export page. One asks to check the corrected output personally.
2. The Implementer fixes the defect once. After verification and publication, the Orchestrator supplies the PR Agent with the current revision, test evidence and both discussions.
3. With both permissions, the PR Agent replies to both threads and resolves only the first. The second stays open for the reviewer who requested another look.

## Consequences

Routine fixes can clear review threads without a manual step. Interpreting a discussion can miss a reviewer's intent, so teams can reserve resolution for reviewers while still allowing replies.
