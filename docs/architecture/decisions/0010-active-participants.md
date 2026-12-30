# ADR 0010 — Active participants in an objection period

**Status** — Accepted

**Later amendments**

- [0134 A14](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · One unsolicited instruction starts the objection clock and is not unanimous agreement by itself. Hold only affected decisions when timing or participation is uncertain.

## Decision

Select participants for each requirement when its objection period opens. Include the instruction's author and people already involved in deciding, discussing or challenging that requirement. Use evidence from the relevant conversation and linked work. Project membership, activity on a different topic in the same ticket and unrelated historical comments do not qualify someone.

For each active participant, count the applicable delay from the same instruction timestamp using their [working days, hours and set time zone](0009-participants-and-calendars.md). Use the latest resulting deadline as the maximum wait for objections. Working hours need no overlap. Record who counted, the supporting evidence and the resulting deadline for the operator.

### Replies during an open objection period

Keep the original deadline when someone joins. Assess their contribution immediately, even if their time zone is unknown. Evaluate each point separately and link the assessment to the supporting comment.

| Contribution | Effect on the point addressed |
| --- | --- |
| Clear agreement | Increase confidence that this point reflects the intended requirement. Leave other points unchanged. |
| Objection or incompatible instruction | Put confirmation of this point on hold until the dispute is resolved. Independent points can proceed. |
| Neutral question or acknowledgement | Leave confidence and timing unchanged unless the context reveals an actual objection. |

Partial agreement does not shorten the wait. A definitive answer from someone [authorized to settle the point](0135-requirement-authority.md) allows [early confirmation](0061-clarification-and-confirmation.md) when no dispute remains. So does explicit agreement from all original active participants if a listed contributor gave the instruction and the decision is not material. Refresh the discussion before confirming. A repeated notification for the same reply adds no evidence.

## Example

1. At 09:00 in Dhaka on Monday 11 January 2027, a developer gives an instruction about CSV exports. A reviewer in Copenhagen has participated in that discussion. Another person only discussed file naming on a different feature.
2. Assume both active participants work 09:00–17:00 locally and the delay is four working hours. The developer reaches four hours at 13:00 in Dhaka, when it is 08:00 in Copenhagen.
3. At 12:45 in Copenhagen, someone joins and writes “I agree with UTF-8, but the importer rejects the new timezone column.” Their time zone is unknown. AgentForge records stronger support for UTF-8 and immediately holds confirmation of the new column.
4. At 13:00 in Copenhagen, or 18:00 in Dhaka, AgentForge refreshes the discussion. UTF-8 can be confirmed if still unchallenged. The column remains disputed until the conflict is resolved.

## Consequences

Unrelated participants cannot delay a requirement. Relevance judgments can miss a contributor, so the console should show the evidence used for selection.
