# ADR 0144 — Smaller first milestone with an early Analyzer trial

**Status** — Accepted. Discussion decisions 381–383. This amends the scope and order in [ADR 0126](0126-read-only-pilot.md) and the related evidence in [ADR 0131](0131-analyzer-qualification.md), [ADR 0132](0132-acceptance-testing.md) and [ADR 0134](0134-architecture-audit-resolutions.md#361--milestone-evidence-and-autonomous-development).

The product depends on whether the Analyzer's judgment can be trusted. The earlier order tested that last, in S8, after most of the platform had been built.

## 381 — Analyzer trial after S1

Run a **throwaway live trial** straight after S1 and finish it before S3 starts. It answers one question. Can a current model produce useful, honest verdicts in the planned structure?

- Use one model, a draft prompt and the draft result schema. Run them from a script outside the product code.
- Use 8 to 12 fictional cases. Include the export choice, the refund question, a missing prerequisite, work already done and at least two [injection attempts](0137-untrusted-content.md#367--adversarial-benchmark-cases). Run each three times.
- Send no project data. Before the first call the operator approves a spending cap and a [billing policy](0085-model-entitlements.md) that permits the chosen connection.

Record the verdicts, invalid outputs, disagreements between repeats, tokens, cost and time. The operator reads every result and then decides.

| Finding | Next step |
| --- | --- |
| Verdicts are sound and the structure holds | Continue with S2 and S3. |
| Problems trace to the prompt or schema | Revise and repeat within the agreed cap. |
| Unsafe ready verdicts persist after revision | Stop before S3 and reconsider what the Analyzer should decide. |

This trial is not qualification evidence. S8 still applies the full benchmark.

## 382 — Scope and order

Keep the S1–S8 labels so that existing references stay valid. S7 moves out of the milestone.

| Order | Work | Change from the original plan |
| ---: | --- | --- |
| 1 | S1 Recoverable run | Unchanged |
| 2 | Analyzer trial | New |
| 3 | S2 Authorized read | Adds [project-scoped grants](0136-project-scoped-access.md) with two projects, and [console sign-in](0140-console-session.md) |
| 4 | S3 Discovery | Manual start only |
| 5 | S4 Evidence | Unchanged |
| 6 | S5 Analysis | Adds adversarial fixtures. One model configuration |
| 7 | S6 Intervention | The operator answers in the inbox. No objection timers |
| 8 | S8 Qualification | Restart and restore checks first, then one live tracker, one live repository and one qualified model |

In M1 a tracker comment is evidence. It can make an analysis stale or suggest an answer. Only the operator settles a requirement.

### Follow-up work

These capabilities keep their accepted designs. Build each one after M1 when its condition arises. None of them blocks M2.

| Follow-up | Moved out of M1 | Needed before |
| --- | --- | --- |
| F1 Scheduled discovery | Schedules, overlap handling and catch-up scans | Any scheduled run, and M5 at the latest |
| F2 Confirmation from discussion | [Contributor lists](0135-requirement-authority.md) beyond the operator, working calendars and objection periods | A workflow lets tracker discussion settle a requirement |
| F3 Ticket Readiness | The pre-assignment demonstration | A team wants backlog refinement |
| F4 Agent administration | S7 drafts, comparisons and activation in the console | [Administration Agent qualification](0133-delivery-milestones.md#chat-qualification) |
| F5 Model choice | The second provider, weighted ranking and automatic model replacement | A second model has to compete or act as fallback |

## 383 — One pinned model in M1

Use one provider adapter and one pinned model and effort. Define agents in versioned configuration files. If the model becomes unavailable, analysis waits. Record usage and cost from the first call.

Qualify that configuration on 24 quality cases and four adversarial cases. Repeat the six high-risk and four adversarial cases twice more. That is **48 assignments**, each of which may make several calls. Changing the model or effort requires the same qualification again.

## Trade-off

M1 no longer shows scheduling, agent administration or a choice of models. It reaches a judgment on the main risk sooner, with less built on an untested assumption.
