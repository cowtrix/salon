---
task: 20261231-1237-docs
address: SAL-TK-1201
workflow: docs
stopped: gate
started: 2026-12-31T01:37:14Z
ended: 2026-12-31T01:38:37Z
branch: sal/tk-1201
base: 1b2273b8d0f8e8c1d8e20cf8c0b4e93ee519d597
tokens: 94332
by-model: claude-opus-5-6=28122, claude-sonnet-5-6=38088
budget: 0
---

# Task 20261231-1237-docs

## Task

> When a plan is finished, salon moves its document from `docs/salon/plans/` to `docs/salon/plans/done/` and rewrites no links to it. Mend the links in the documentation that this has broken.
>
> Known:
> - `docs/salon/manual/plugins/design.md`, about line 332, links to `../../plans/SAL-PL-92-git-submodules.md`. That document is in `docs/salon/plans/done/`.
> - `docs/salon/manual/plugins/evidence.md`, about line 198 as SAL-PL-100 lands it, links to "How to measure" in `../../plans/SAL-PL-100-construction-guard-trial-and-test-cost.md`. That document moves to `done/` once SAL-PL-100 has landed.
>
> Correct each link to `../../plans/done/...` and keep its anchor. Look at where each document really is before you change its link. If SAL-PL-100's document has not moved yet, leave its link and say so. Then search `docs/salon/manual`, `docs/salon/concepts`, `docs/salon/design.md` and `docs/salon/README.md` for any other link to a document in `docs/salon/plans/` that is not at the path given, and mend those too. Change nothing else in the text.
>
> It is done when every link from those documents to a plan's document leads to a file that exists, with its anchor where it has one.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-6 (high) | passed: I mended the two broken links, and found no others in the documents named. SAL-PL-92's and SAL-PL-100's documents are both in `docs/salon/plans/done/`, so I changed both links:  - `docs/salon/manual/plugins/design.md:325`: the SAL-PL-92 link now goes to `../../plans/done/SAL-PL-92-git-submodules.md`. The task put it at about line 332, which is a different link and already correct. - `docs/salon/manual/plugins/evidence.md:198`: the "How to measure" link now goes to `../../plans/done/SAL-PL-100-construction-guard-trial-and-test-cost.md#how-to-measure`. That document has a "How to measure" heading, so the anchor still works.  I searched `docs/salon/manual`, `docs/salon/concepts`, `docs/salon/design.md` and `docs/salon/README.md` for other links to plan documents. The rest point to `codex_adapter_plan.md` and `submodule_consumer_branches_plan.md`, which are still in `docs/salon/plans/`, so they are correct. The plan paths written in backticks in those documents also exist.  I checked by searching and listing the files; I did not run a Markdown link checker. | 38088 | 7a820625 |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 56244 |  |

## Texts that judged

- review attempt 1: role `F8F8C9B6EB895510`, templates `2335C7A7A982841B`

## Tool calls

- write attempt 1: `search_files` 10, `list_files` 1, `read_file` 2
- review attempt 1: `read_file` 1, `list_files` 1, `search_files` 12

## Friction

None the log has.

## Files reported changed

- `docs/salon/manual/plugins/design.md`
- `docs/salon/manual/plugins/evidence.md`
