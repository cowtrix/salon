---
task: 20261223-1415-reviewed
address: SAL-TK-721
workflow: reviewed
steps: SAL-PL-61p.2
stopped: reviewed
started: 2026-12-23T03:15:02Z
ended: 2026-12-23T03:27:12Z
branch: sal/tk-721
base: f39337bc4705633803c273affd288843f6d82981
tokens: 101093
by-model: claude-opus-5-5=21398, claude-sonnet-5-5=58297
budget: 0
---

# Task 20261223-1415-reviewed

## Task

> Name the change that cut reading by commit and file from `git log db030a749ccd..815c45510e10 -- src/`
>
> This is part SAL-PL-61p.2 of step SAL-PL-61p of the plan in docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md. The step's line, as the user approved it: **Find why reading fell at 815c45510e10.** From the git history of `src/` between the commits that builds `db030a749ccd` and `815c45510e10` name, and the figures in `docs/salon/manual/compression-baseline.md`, find the change that most likely cut characters read per first implement attempt from 130,000–330,000 to about 50,000, the whole-file share from about 70% to 32–42%, and compressed attempts from 48 of 94 to 2 of 51. The task logs are not in a task's worktree, so the step works from the history and the committed figures. Add a section "Why reading fell" to `docs/salon/manual/compression-baseline.md` that names the likely change by commit and file, with its evidence, and says it is likely and not proven, and whether compression can be expected to return. The step changes no source and no test.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: This step has no shell, git log or git show, and .git cannot be listed or read, so I cannot see the commits between db030a749ccd and 815c45510e10 or their diffs. Naming a commit and file without a diff would be a guess. The existing "Why reading fell" section already records what the committed task records show (no change found). To finish SAL-PL-61p.2, run a step with git, or paste the output of `git log --stat db030a749ccd..815c45510e10 -- src/` and `815c45510e10..b0d779b70678`, plus the diffs of any change to StepFiles*.cs, StepTools.cs, McpToolServer.cs, src/Salon.Core/Texts/ or src/Salon.Providers.ClaudeCode/. | 34442 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I rewrote the "Why reading fell" section of `docs/salon/manual/compression-baseline.md` with the findings from the 2026-12-23 session, and ticked SAL-PL-61p.2 (which completes step p). I could not check any of the findings. This step had no git and no task logs, so I took the figures and the Claude Code versions as given. The section says so.  - **Opening:** "No change is found" now reads "No commit is the likely cause". It says the likely cause is a new Claude Code version, that this is likely and not proven, and that the findings came from the session beside salon and no task could check them. - **New findings:** I added the findings on commits, task size, the Claude Code version and past low compression. The size findings are a table by changed-file band. - **Whether compression returns:** it depends on things outside this repository. SAL-PL-61m should compare only attempts from after 2026-12-22 12:27 and name the Claude Code versions in use. - **Kept and removed:** I kept the placement of the builds in time and the point that reads did not move to an unlogged tool. I removed the old window list, the other candidates and the "what a person with git would check" part, since the findings replace them.  Only that section changed. No source or test changed, and I ran no build or tests. | 23855 | 9f44cd9d |
| check | 1 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: The session's figures and versions are taken as given   The commit list, the counts by size band, the median tool calls and output tokens, and the Claude Code install times come from the session beside salon on 2026-12-23. As the note expected, this review had no git and no task logs, so it could not check them. The section says that no task could check them. - follow-up: "The cause is not known" now sits above the conclusion   The section "Compression fell within the range" of docs/salon/manual/compression-baseline.md still ends with "The cause is not known." The note limited the edit to "Why reading fell", so this was right to leave. A later edit could add "; see Why reading fell" so the two sections do not seem to disagree. | 42796 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `E40A50D374F4273B`

## Checks

- check attempt 1: `build` skipped: nothing it reads changed
- check attempt 1: `test` skipped: nothing it reads changed

## Tool calls

- implement attempt 1: `read_file` 3, `list_files` 1, `search_files` 1
- implement attempt 2: `search_files` 1, `read_file` 2, `plan_step` 1
- review attempt 1: `read_file` 2

## Escalations

- implement: Cannot be done as asked: This step has no shell, git log or git show, and .git cannot be listed or read, so I cannot see the commits between db030a749ccd and 815c45510e10 or their diffs. Naming a commit and file without a diff would be a guess. The existing "Why reading fell" section already records what the committed task records show (no change found). To finish SAL-PL-61p.2, run a step with git, or paste the output of `git log --stat db030a749ccd..815c45510e10 -- src/` and `815c45510e10..b0d779b70678`, plus the diffs of any change to StepFiles*.cs, StepTools.cs, McpToolServer.cs, src/Salon.Core/Texts/ or src/Salon.Providers.ClaudeCode/.

## What the human did

- after implement escalated, had implement run again: Rewrite the section "Why reading fell" of docs/salon/manual/compression-baseline.md with the findings below. Replace its opening "No change is found" with the conclusion. Keep the parts that still hold: the builds placed in time, and why reads did not move to an unlogged tool. Say that the findings came from the session beside salon on 2026-12-23 and that no task could check them. Edit only that section, and tick SAL-PL-61p.2. You need no git for this.  1. No commit is the cause. In db030a749ccd..815c45510e10 nothing changed in StepFiles*, StepTools.cs, PromptBuilder.cs, Salon.Providers.ClaudeCode, the workflow templates, salon.json or AGENTS.md. In Texts/ only desk.md and quoted-evidence.md changed (b781fcaf, 1017df6b), which no implement step is given.  2. Smaller tasks explain part of it at most. First implement attempts of reviewed tasks, before (96, to 2026-12-21 11:04 local) and after (60, from 2026-12-22 12:27 local): - 3 to 5 changed files: 4 of 17 compressed before, 0 of 20 after; median tool calls 29, then 17. - 6 to 11 files: 13 of 36, then 0 of 22; calls 47, then 30. - 12 or more: 30 of 36, then 2 of 11; calls 90, then 46. Median output tokens per attempt: 26,350, then 12,630. The model id was the same. These counts include a few attempts salon measure leaves out.  3. The likely cause is a new Claude Code version. No reviewed task's first implement attempt began between those two times. Claude Code 2.1.354 was installed on this machine on 2026-12-22 at 06:38 and 2.1.355 at 19:02, both local. The sessions of the Desk and of plan owners record 2.1.352 and 2.1.353 before the gap, and almost all 2.1.354 or later after it. Steps' own sessions record no version, so theirs is inferred. This is a match in time, not proof: the build and the tasks changed as well, and what changed in Claude Code was not looked up.  4. Compression has been low before. Build 9dca01baa0b7 (15 December) had 0 of 22, e1aa08a4a620 1 of 8 and 11cee8a865e8 2 of 12, all with fewer changed files than their neighbours.  Conclusion on whether compression returns: it depends on things outside this repository, and a later Claude Code version could bring it back. It also means SAL-PL-61m should compare only attempts from after 2026-12-22 12:27, and name the Claude Code versions in use, because a new version could hide or imitate the effect of the brief rule. salon does not record the version with a step.

## Friction

- stopped: implement attempt 1: escalated: "Cannot be done as asked: This step has no shell, git log or git show, and .git cannot be listed or read, so I cannot see the commits between db030a749ccd and 815c45510e10 or their diffs. Naming a commit and file without a diff would be a guess. The existing "Why reading fell" section already records what the committed task records show (no change found). To finish SAL-PL-61p.2, run a step with git, or paste the output of `git log --stat db030a749ccd..815c45510e10 -- src/` and `815c45510e10..b0d779b70678`, plus the diffs of any change to StepFiles*.cs, StepTools.cs, McpToolServer.cs, src/Salon.Core/Texts/ or src/Salon.Providers.ClaudeCode/."
- waited: implement attempt 1: the escalation stood 10 min until it was acted on
- review finding: review attempt 1: passed with findings: "- unverified: The session's figures and versions are taken as given   The commit list, the counts by size band, the median tool calls and output tokens, and the Claude Code install times come from the session beside salon on 2026-12-23. As the note expected, this review had no git and no task logs, so it could not check them. The section says that no task could check them. - follow-up: "The cause is not known" now sits above the conclusion   The section "Compression fell within the range" of docs/salon/manual/compression-baseline.md still ends with "The cause is not known." The note limited the edit to "Why reading fell", so this was right to leave. A later edit could add "; see Why reading fell" so the two sections do not seem to disagree."

## Files reported changed

- `docs/salon/manual/compression-baseline.md`
