# ADR 0142 — Keeping evidence valid when a commit ID changes

**Status** — Accepted. Discussion decisions 376–377 refine [merge verification](0020-wait-for-merge.md) and [change manifests](0102-delivery-contracts.md).

Evidence is tied to exact revisions. A squash merge, a rebase merge and a later signature each create a new commit ID for the same content. Record the commit ID, its parents and its **tree ID**, which identifies the content, for every verified revision.

## 376 — Merges made outside AgentForge

To confirm that a required change reached the target, use the first applicable check.

| Check | Accept when |
| --- | --- |
| Commit history | The verified commit is an ancestor of the current target. This covers ordinary merges. |
| Provider record | The host reports the PR as merged, the merged head equals the verified revision and the resulting commit is on the current target. This covers squash and rebase merges. |
| Content | No usable PR record exists, but the complete change matches a change on the target. |
| Operator | None of the above settles it. Show the evidence and ask. |

If the merged head differs from the verified revision, assess the added commits before releasing dependent work. In every case, confirm that the current target still contains the change, since it could have been reverted. A failed content match does not prove absence, because the target may have edited nearby lines.

A merge can change behavior even when the PR did not change. Reuse test evidence only if the resulting tree equals a [prospective merge that was tested](0051-target-branch-updates.md). Otherwise recheck what the dependent work relies on.

## 377 — Finalize and sign before verification

When a repository requires signed commits, sign them **after the Implementer's handoff is validated and before Review or QA**. Review, QA, approval and publication then all refer to one unchanging commit ID.

1. The Implementer returns unsigned commits. Its sandbox never holds a signing key.
2. A trusted Git component checks the author, committer and public metadata, signs the commits and records the original and final IDs.
3. Review and QA verify the final revision. The PR Agent publishes that same revision.

Unit test evidence from the sandbox carries over only when each final commit has the same tree, message and author as its original and the same parents apart from recorded replacements. Check this deterministically. If anything else changed, treat it as a new revision.

If the key is unavailable, hold the change before verification and tell the operator. Do not sign at publication, because that would replace the revision the operator approved. Follow the repository's identity requirements and keep the key in [protected storage](0119-host-access.md#266--credential-storage).

## Example

1. PR head R7 passes QA. A maintainer squash-merges it, creating S1 on the target.
2. The Git adapter finds that R7 is not an ancestor of the target. The host reports the PR merged with head R7 and result S1, and S1 is on the target.
3. The merge is confirmed. The tree of S1 equals the tested prospective merge, so its evidence still applies. The dependent ticket starts from the current target.

## Verification

Test ordinary, squash and rebase merges, a commit added just before merging, a reverted merge and a missing PR record. Test signing with an unavailable key and with a changed tree.

## Trade-off

Each rework cycle needs signing again. Operators whose keys require a manual step will see an extra wait before verification.
