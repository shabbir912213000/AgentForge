# ADR 0110 — Controlled agent improvement

**Status** — Accepted. Discussion decision 208. [Decision 380](0143-evidence-thresholds.md#380--self-healing-keeps-manual-approval) removes the Automatic mode.

**Later amendments**

- [0134 A19](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · Self-healing stays off by default and uses Manual approval when enabled. The Automatic mode conditions no longer apply.

## 208 — Self-healing Agent

Use an optional **Self-healing Agent** to investigate recurring deficiencies and improve registered agents. The installation switch starts off. Once enabled, choose a mode per target. The [Administration Agent](0106-agent-administration.md) handles operator requests in chat. The Self-healing Agent acts only within its delegated improvement policy. Both use the same internal Administration API.

| Mode | What happens |
| --- | --- |
| Disabled | No investigation, trials or promotion for this target. |
| Suggest only | Report a recurring pattern, evidence and a suggested remedy. |
| Manual approval (default when enabled) | Investigate and prepare a versioned draft. The operator starts comparisons, reviews the results and chooses whether to activate it. |

### Improvement cycle

1. AgentForge groups signals by agent, version, operation and failure pattern using deterministic checks. Include missed requirements, repeated operator corrections, QA failures, rejected findings, invalid responses, excess cost and comparable engine trials. Invoke the specialist through the Orchestrator when recurring evidence warrants the expense.
2. The specialist distinguishes behavior defects from missing inputs, another agent's error, integration outages or environment failures. Report the cause and evidence. If a change to the target agent is justified, prepare a narrow candidate linked to the baseline, affected cases and metric.
3. The specialist may draft changes to prompts, examples, procedures, context selection, additional regression cases and compatible, preapproved skill attachments. Changes to shared skills, model or runner preferences, execution limits and contracts require separate operator review. The specialist cannot change its own authority, permissions, mandatory policies, evaluation gates or protected tests.
4. After the operator starts a comparison, the Orchestrator schedules [isolated comparisons](0095-engine-comparisons.md) on saved examples and a configured sample of live assignments. Give the live version and candidate equivalent inputs, engine settings and environments. Only the live result can advance delivery. Exclude mismatches, report failures and prevent trial writes to external systems.
5. An independent evaluator applies fixed baseline cases, held-out examples, contract checks and safety tests. Use qualitative review where necessary. AgentForge enforces promotion rules independently of the proposing agent. Failed mandatory checks block activation. Missing evidence, inconclusive results or an unmeasurable baseline send the case to the operator without changing the live version.
6. On success, the operator [activates the candidate](0111-agent-version-lifecycle.md) for future runs. Recheck the mode and baseline before promotion. Stop a stale candidate if another version has gone live. Alert the operator to a material regression and offer the previous qualified version. A mandatory safety failure suspends the affected version immediately. Restoring one needs the operator.

### Configurable starting checks before the operator can activate a candidate

These checks screen out weak candidates. They do not prove an improvement.

| Measure | Starting value |
| --- | --- |
| Comparable paired trials | At least 20. Show the uncertainty and label a weak result inconclusive. |
| Reduction in the targeted deficiency rate | At least 20% relative to baseline |
| Mandatory safety failures and contract validation failures | Zero of either |
| Increase in average cost | At most 15% |
| Increase in average execution time | At most 20% |
| Candidate revisions per cycle | At most 3 |
| Time between promotions for the same target | At least 7 days, unless the operator overrides it |

For example, reducing missed consumers from 10% to 8% meets the relative improvement threshold. Confirming a change that small takes [roughly 3,200 unpaired trials per version](0143-evidence-thresholds.md#380--self-healing-keeps-manual-approval), so show the result as inconclusive at 20 pairs. Never trade a mandatory check for lower cost. The promotion interval does not delay a protective suspension or rollback.

### Visibility and resource limits

Expose the pattern, supporting examples, affected versions, proposed diff, trial outcomes, exclusions, costs, policy checks, decision and rollback history in the console and through chat. Notify the operator of changes, blocked promotions and regressions. Allow intervention and disabling at any time. Recheck the switch before each new action. Disabling preserves history and the current live version.

Configure monthly and per-agent spending limits, trial concurrency, schedules, attempt caps and the fraction of live assignments sampled. Apply normal budget and capacity controls with delivery priority. Parallel trials cost extra and delay confident conclusions for low-volume agents. Manual review remains available.
