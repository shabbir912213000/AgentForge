# ADR 0061 — Clarification, early confirmation and reanalysis

**Status** — Accepted. Discussion decisions 66–69 refine [comment authority](0008-requirement-comments.md) and the earlier objection-period rule in [ADR 0010](0010-active-participants.md).

**Later amendments**

- [0134 A14](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · One unsolicited instruction starts the objection clock and is not unanimous agreement by itself. Hold only affected decisions when timing or participation is uncertain.

## 66 — Consolidate clarification

Use one operator inbox item per ticket. Group unresolved decisions by stable question ID. Show each question, options, recommendation, impact and evidence already checked. Match replies to the questions they answer. Reuse prior answers only while scope and supporting evidence still apply. Preserve partial answers and outstanding items across restart. The first milestone drafts questions locally. External posting requires separate authorization in a later milestone.

## 67 — Treat the objection period as a maximum

For a clear new instruction, start with a maximum of **four local working hours** for objections. Configure this per project, including zero. Allow shorter or zero delays for verified individuals. A known answer or a low-risk engineering assumption needs no new timer. The maximum bounds the time allowed for objections to a clear instruction. It cannot turn an unanswered question into an answer.

| Evidence on one point | Action after refreshing the relevant sources |
| --- | --- |
| An objection or incompatible instruction remains unresolved | Hold the disputed point, even at expiry or for an immediate exception. Neither silence nor agreement settles an active dispute. |
| A definitive answer from someone [authorized to settle it](0135-requirement-authority.md) resolves the outstanding question | Confirm immediately. |
| An answer or instruction comes from an unlisted account | Show it as evidence. Keep the point open. |
| The decision is [material](0135-requirement-authority.md#363--material-decisions-need-an-explicit-answer) | Wait for an explicit answer from the operator or a named owner. No timer or group agreement confirms it. |
| All original active participants explicitly agree with a listed contributor's instruction | Confirm immediately. |
| Only some agree, or a later participant adds support | Record support for that point. Keep the original deadline unless a definitive answer resolves it. |
| Maximum reached with a clear, unchallenged instruction from a listed contributor | Confirm the instruction. An unanswered question cannot be settled by a timer. |

A meaningful edit restarts the clock only for the changed point. A later objection reopens the affected decision and triggers impact assessment. If a refresh fails, preserve uncertainty and retry. Never infer agreement from an unavailable discussion.

## 68 — Apply local calendars

Use the editable [working calendar defaults and inheritance order](0009-participants-and-calendars.md#working-calendar-defaults). Freeze the [original active participant set](0010-active-participants.md) for each point and use the latest calculated deadline as its maximum. A later participant's time zone is unnecessary. Missing zones hold only calculations that depend on them. Temporal preserves waits without occupying a worker.

## 69 — Resume automatically

The Orchestrator refreshes affected evidence when a relevant answer is confirmed or a prerequisite is restored. Reassess affected findings and the overall verdict automatically. Keep manual reanalysis available. Preserve partial answers while other prerequisites are missing. Group confirmed changes waiting at dispatch into one assessment. Later changes collect for the next assessment. Deduplicate unchanged evidence, recheck freshness before acceptance and interrupt invalidated work under [impact-based re-evaluation](0007-evidence-and-rework.md).

```mermaid
flowchart TD
    Q[Operator inbox and current discussion] --> E[Refresh evidence for each point]
    E -->|Disputed| W[Wait for resolution]
    E -->|Unanswered question| W
    E -->|Instruction still pending before expiry| T[Keep maximum deadline]
    T -->|New reply or expiry| E
    W -->|Discussion changes| E
    E -->|Authorized answer or full agreement| R[Reassess affected findings]
    E -->|Unchallenged low-risk instruction at expiry| R
    R --> V[Validate updated verdict and remaining questions]
```

## Example and trade-off

1. Three active participants discuss a low-risk export format. One, a listed contributor, requests a new format at 09:00. A second agrees at 09:30. With a shared local calendar, the maximum deadline remains 13:00.
2. The third participant agrees at 10:00. After checking that no objection remains, AgentForge confirms the change immediately. An unrelated question stays open.
3. A late objection reopens the format decision only. The extra assessment costs another call but avoids acting on disputed instructions.
