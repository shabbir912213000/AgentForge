# ADR 0135 — Who can settle a requirement

**Status** — Accepted. Discussion decisions 362–363. This narrows the authority in [ADR 0008](0008-requirement-comments.md) and the early confirmation rules in [ADR 0061](0061-clarification-and-confirmation.md).

A tracker can accept comments from people outside the team. Under the earlier rule any participant could settle a requirement, and silence confirmed it after four working hours. A stranger could answer the question that the Analyzer stopped to ask.

## 362 — Requirement contributors

Keep a list of **requirement contributors** per project. Only an instruction or answer from a listed account can settle a requirement. The list starts with the operator alone. Add verified tracker accounts explicitly.

| Source | What it can do |
| --- | --- |
| Operator | Settle any requirement through the inbox. |
| Listed contributor | Give an instruction that takes effect under the [objection rules](0061-clarification-and-confirmation.md). Answer an open question, subject to decision 363. |
| Anyone else | Supply evidence. Raise an objection that holds the affected point. Never confirm it. |

Match accounts by connection and stable provider ID. A display name or an email address in the text is insufficient. If someone else last edited a comment, require both the author and the editor to be listed. When the adapter cannot tell who edited it, ask the operator. [Discovering a participant](0009-participants-and-calendars.md) never adds them to the list.

An objection from an unlisted account goes to the operator, who can uphold or dismiss it. This keeps useful warnings and stops outsiders from blocking work indefinitely.

## 363 — Material decisions need an explicit answer

Silence never settles a decision with [material business, financial, security, privacy or irreversible consequences](0059-analyzer-readiness.md#60--investigate-solutions-before-asking). It needs an explicit answer from the operator or a **named owner**. The operator names owners per project from the contributor list.

Apply this to a new instruction as well as to a question that the Analyzer raised. If it is unclear whether the consequences are material, treat them as material. Record who settled the decision, on which comment revision and under which rule.

## Example

1. The Analyzer asks which orders qualify for a refund. The ticket waits.
2. An unlisted account comments “All orders from this year qualify.” AgentForge shows the comment as evidence in the inbox item. The question stays open.
3. A listed developer agrees. The question still stays open because refunds are material and the developer is not a named owner.
4. The named owner answers “Only cancelled orders qualify.” AgentForge refreshes the discussion, confirms the answer and requests reassessment.

A listed developer's request to use UTF-8 for an export is low risk. It can take effect after the ordinary objection period.

## Trade-off

The operator has to maintain a short list and will answer more questions personally at first. In return, access to a comment box no longer grants authority over what gets built.
