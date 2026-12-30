# T.2 · Record the supervised Analyzer decision

**Pending.** [S3](backlog/discovery.md#s3--manual-discovery) needs S2 and an explicit operator **Continue** after [T.2](backlog/foundation.md#t2--run-the-supervised-trial-and-record-the-decision). This offline check makes no calls, grants no authority and gives no S8 benchmark credit.

**This M1 permits included subscription usage only.** If the supervisor cannot verify an included route, sufficient quota and enforced protection against overage, keep T.2 and S3 on hold. Never fall back to paid API calls or credits. The [T.1 calculator](analyzer-trial.md#cost-and-authority) can estimate paid routes for planning, but those routes cannot satisfy this decision.

## Prepare a private record

From the repository root with Node 24.14.0, print the inactive template. Save a fresh copy privately as `.local/t2-decision.json` on the trusted operator host. Preserve earlier attempts and decisions separately. Keep credentials, raw responses and billing records out of the template, workers and Git.

```powershell
node tools/development/trial/decision.mjs template
```

Use Unix milliseconds for times, integer micro-USD for amounts and lowercase SHA-256 digests of retained private evidence for fields ending in `Ref`. Keep the generated trial, labels and input hashes unchanged.

1. **Operator before any call.** Separately approve the pinned model version, effort, connection, [billing route and policy](architecture/decisions/0085-model-entitlements.md), quota and zero spend cap. Record a local operator ID, `approvedAt`, `approvalRef` and `config.approval` of `operator-approved` only after approval. A development charter cannot authorize inference.
2. **Supervisor.** Verify `route` is `subscription`, `entitlement` is `included`, `policy` is `included-only` and `noOverage` is true. Capture the rate source and effective interval. Confirm `quotaCalls` covers all 30 calls and recheck remaining capacity and entitlement before each call. Verify the token limits including reasoning. Require explicit numeric zero for `inputRate`, `outputRate`, `otherUnitBound`, `cap`, `spent` and `reserved`. Hold if any amount is unknown or nonzero, including earlier spend and outstanding reservations.
3. **Supervisor after the separately authorized trial.** Verify all 30 calls used that configuration and the exact fictional assignments before setting `live` true. Retain each request, raw response, timing, usage, reservation and charge under its own `evidenceRef`. Copy `status` and `verdict` from the [T.1 scorer](analyzer-trial.md). Verify every `reservation` and `charge` and the batch `actualSpend` are each zero. Report missing results and hold.
4. **Operator after review.** Read every result including failures. Mark each reviewed and explain invalid outputs, rubric mismatches and every conflicting repeat in `disposition`. Record the decision, rationale, time and separate `decisionRef`. Follow [ADR 0144](architecture/decisions/0144-first-milestone-scope.md#381--analyzer-trial-after-s1) for revision or Stop. Continue requires sound judgment and structure.

## Next session

The trusted supervisor verifies the operator and original evidence, then checks the same private record before planning S3.

```powershell
node tools/development/trial/decision.mjs validate .local/t2-decision.json
```

Success prints only the decision digest and current trial digest. Compare both against the reviewed plan. Hold on any change, missing evidence or case with no usable verdict. The validator checks consistency. It cannot authenticate the operator, verify external observations or judge answer quality. A successful check alone never starts work.
