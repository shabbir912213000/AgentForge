# T.1 · Offline Analyzer trial

[Backlog](backlog/foundation.md#trial--test-the-analyzer-assumption) · [Trial decision](architecture/decisions/0144-first-milestone-scope.md#381--analyzer-trial-after-s1) · [Script](../tools/development/trial/trial.mjs) · [Fictional cases and scoring notes](../tools/development/trial/cases.json)

From the repository root with Node 24.14.0, run the commands below. No dependency installation, provider credentials or product services are needed.

```powershell
node tools/development/trial/trial.mjs dry-run
node tools/development/trial/trial.mjs assignments
node --test tools/development/trial.test.mjs
```

The dry run produces 30 labels, three per case. It injects two structurally valid but conflicting export decisions and one malformed answer, then verifies all three classifications. The assignment payload contains the draft prompt, schema and untrusted data for one requirement. Keep the answer key and the other repetitions outside each model session. These ten public examples are excluded from S8 holdouts.

The scoring script accepts a JSON object keyed by assignment label with **raw answer strings** as values. Use `node tools/development/trial/trial.mjs score .local/outputs.json`. Missing attempts, invalid answers, rubric mismatches and inconsistent verdicts are distinct. A structurally plausible answer still needs operator review against the evidence and disqualifying errors. Hold suspicious instructions for review, even if the model recognized them. A trial cannot confirm eligibility for delivery.

## Cost and authority

The [current M1 charter](m1-execution.md) allows included subscription usage only. Any paid examples here illustrate the offline calculator. T.2 requires a verified zero-cost route with overage disabled.

The built-in fixture names an invented model and simulated API connection. With **fictional** rates of 2 and 8 micro-USD per input and output token, 1,400 expected input and 600 expected output tokens per attempt give $0.228 for 30 assignments. Enforced maxima of 3,000 and 2,000 would bound this hypothetical batch at $0.66. The example has unknown entitlement, included-only policy, no approval, and a zero spend cap. The measured incremental charge for the offline run is zero.

For planning, copy the dry run's `fixture` object into a private file and run `node tools/development/trial/trial.mjs preflight .local/estimate.json`. It exits nonzero for missing approval, route mismatch, unknown prices, unavailable quota or insufficient cap after spend and reservations. A positive arithmetic check has no execution authority. This script has **no network transport**.

For [T.2](backlog/foundation.md#t2--run-the-supervised-trial-and-record-the-decision), identify one real, versioned model, reasoning effort, connection, rate source and effective interval, quota, approved billing policy and operator cap. Follow [entitlement rules](architecture/decisions/0085-model-entitlements.md). Replace every simulated value. Verify provider-enforceable token limits including reasoning, account for other billable units and reserve the maximum before each call. Refuse unknown bounds. Keep the live adapter and credentials private.

Record the prompt and schema digest, exact inputs, raw outputs, time, token counts, reservations and real charges per attempt. Review every result, including failures. The operator decides Continue, revise within budget, or Stop. S2 is complete. S3 requires the [reviewed T.2 decision](t2-decision.md) and separate development authority.
