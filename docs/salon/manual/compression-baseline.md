# Compression baseline

What `salon measure` gave on this repository before the compression note of SAL-PL-61 was built.
Later measurements of the note and of the brief rule are compared with this one. "Measuring
compression" in `commands.md` has the definitions. The figures show association, not cause.

## How it was taken

- **Date:** 2026-12-23.
- **Build that ran the command:** the branch of SAL-PL-61 at `aa157dda7156`, built from source.
- **Range:** from 2026-12-18, up to and not including 2026-12-23, in UTC.
- **Sample:** 145 finished attempts, 50 of them compressed. Three more were left out: one never
  finished, and two were run by more than one build.
- **Missing evidence:** none. Every read has a recorded size. Overviews are not recorded.

```
salon measure --since 2026-12-18 --until 2026-12-23 --build 24a5a1b7f56d --build 3bf3be5cf145 --build 429d29256ebf --build 7b14ab1e42ff --build 815c45510e10 --build b0d779b70678 --build d0031d65cc18 --build db030a749ccd --build fa339ecc92be
```

These are all the builds in the range. Naming them makes the command print their totals together.

## Compression fell within the range

The builds are in the order they were made.

| Build | Attempts | Compressed | Characters read per attempt | Whole-file share |
|---|---|---|---|---|
| `3bf3be5cf145` | 21 | 12 | 327,360 | 100% |
| `429d29256ebf` | 13 | 7 | 327,829 | 100% |
| `d0031d65cc18` | 35 | 17 | 231,172 | 58% |
| `fa339ecc92be` | 4 | 1 | 201,193 | 64.3% |
| `7b14ab1e42ff` | 13 | 7 | 190,781 | 72.7% |
| `24a5a1b7f56d` | 4 | 3 | 267,388 | 72.9% |
| `db030a749ccd` | 4 | 1 | 133,347 | 70.8% |
| `815c45510e10` | 25 | 1 | 53,239 | 32% |
| `b0d779b70678` | 26 | 1 | 48,275 | 42.1% |

On the first seven builds 48 of 94 attempts were compressed. On the last two, 2 of 51 were. The
model and `compressAt` were the same throughout. The cause is not known.

A total over the whole range therefore mixes two different states. Compare a later build with the
last two builds as well as with the total. With 2 compressed attempts, those two builds say nothing
reliable about rereading.

## Why reading fell

No commit is the likely cause. The likely cause is a new Claude Code version. This is likely and not
proven. The findings below came from the session beside salon on 2026-12-23, and no task could
check them. The step itself had no git.

**No commit.** In `db030a749ccd..815c45510e10` nothing changed in `StepFiles*`, `StepTools.cs`,
`PromptBuilder.cs`, `Salon.Providers.ClaudeCode`, the workflow templates, `salon.json` or
`AGENTS.md`. In `Texts/` only `desk.md` and `quoted-evidence.md` changed (`b781fcaf`, `1017df6b`),
and no implement step is given either.

**Smaller tasks explain part of it at most.** First implement attempts of reviewed tasks, before
(96, to 2026-12-21 11:04 local) and after (60, from 2026-12-22 12:27 local):

| Changed files | Compressed before | Compressed after | Median tool calls |
|---|---|---|---|
| 3 to 5 | 4 of 17 | 0 of 20 | 29, then 17 |
| 6 to 11 | 13 of 36 | 0 of 22 | 47, then 30 |
| 12 or more | 30 of 36 | 2 of 11 | 90, then 46 |

Median output tokens per attempt: 26,350, then 12,630. The model id was the same. These counts
include a few attempts that `salon measure` leaves out. Every size band fell, so the mix of tasks
is not the whole of it.

**A new Claude Code version.** No reviewed task's first implement attempt began between those two
times. Claude Code 2.1.354 was installed on this machine on 2026-12-22 at 06:38 and 2.1.355 at
19:02, both local. The sessions of the Desk and of plan owners record 2.1.352 and 2.1.353 before
the gap, and almost all 2.1.354 or later after it. The sessions of steps record no version, so
theirs is inferred. This is a match in time, not proof: the build and the tasks changed as well,
and what changed in Claude Code was not looked up.

**Compression has been low before.** Build `9dca01baa0b7` (15 December) had 0 of 22,
`e1aa08a4a620` 1 of 8 and `11cee8a865e8` 2 of 12, all with fewer changed files than their
neighbours.

**The builds in time.** A build id is the first 12 characters of the commit it was made from
(`KnownBuild` and `BuildLabel` in `src/Salon.Cli/Program.cs`). Three builds appear as the `base:` of a
record, and a fourth in the output below:

- `fa339ecc92be`: `docs/salon/tasks/20261219-0222-reviewed`, started 2026-12-18T15:22Z.
- `429d29256ebf`: the unfinished attempt of `20261219-0115-reviewed-2` in the output below. Its
  folder name is in local time, UTC+11, so it began about 2026-12-18T14:15Z.
- `7b14ab1e42ff`: SAL-TK-621 (`docs/salon/tasks/20261219-1729-reviewed`, started
  2026-12-19T06:29Z) and the run of SAL-PL-55.
- `815c45510e10`: SAL-TK-651 (`docs/salon/tasks/20261222-1227-reviewed`, started 2026-12-22T01:27Z)
  and the run of SAL-PL-58.

`24a5a1b7f56d`, `db030a749ccd` and `b0d779b70678` are the base of no record. By the table's order
`24a5a1b7f56d` and `db030a749ccd` come after `7b14ab1e42ff` and before `815c45510e10`, so
`db030a749ccd` was made between 2026-12-19T06:29Z and 2026-12-22T01:27Z, and `b0d779b70678` after
the latter. `3bf3be5cf145` and `d0031d65cc18` are placed only by the table.

**Reads did not move to an unlogged tool.** `ClaudeCommand.Arguments` passes `--tools ""` and
allows only `mcp__salon__*` tools to a step. If reads had moved, compression would not have
fallen with them, for the provider logs it. Both fell, so the fall in reading is likely real.

**Whether compression returns.** It depends on things outside this repository, and a later Claude
Code version could bring it back. So `SAL-PL-61m` should compare only attempts from after
2026-12-22 12:27, and name the Claude Code versions in use, because a new version could hide or
imitate the effect of the brief rule. salon does not record the version with a step.

## Against the plan's figures

The plan gives the person's own figures for attempts since 18 December. The same command with
`--until 2026-12-21` covers the same number of attempts.

| Figure | Plan | Until 2026-12-21 | Until 2026-12-23 |
|---|---|---|---|
| Compressed | 48 of 93 | 48 of 93 | 50 of 145 |
| Reread after compression | 72% | 72.4% | 72.1% |
| Read files named in the brief, compressed | 38% | 25.2% | 25.8% |
| Read files named in the brief, not compressed | 53% | 39.5% | 43.9% |
| Changed files named in the brief, compressed | 44% | 29.6% | 30.1% |
| Changed files named in the brief, not compressed | 54% | 44.9% | 50.7% |

The compression and rereading figures are reproduced. The brief coverage is not: it is lower
here in all four rows. `salon measure` adds up the files of all attempts before it divides, so an
attempt with many files weighs more, and it does not count a bare file name. An average of each
attempt's own share, with bare file names counted, gives about 40% and 55% for changed files,
which is nearer to the plan's 44% and 54%. How the plan's figures were counted is not recorded, so
this is a likely reason and not a certain one. In both, compressed attempts had briefs that named
fewer of their files.

The figures of `salon measure` are the baseline from here.

## Brief rule

What `salon measure` gave for tasks run on builds that hold the brief rule of `SAL-PL-61k`, against
the baseline above. Taken for `SAL-PL-61m`.

- **Date:** 2026-12-24, with build `e6b97f657dba` of salon.
- **Sample:** 73 finished attempts, started from 2026-12-23 18:48 to 2026-12-24 17:54, local time
  (UTC+11). One was compressed.
- **Builds:** `122afc55afe5` (55 attempts), `f9f25635a902` (14) and `80255b9ccac3` (4).
- **Exclusions:** no attempt of these builds was left out, and none has a gap in its log.
- **Claude Code:** 2.1.356 (2 attempts), 2.1.357 (64) and 2.1.358 (7), as the logs record it.
- **Models:** the implementer was `claude-sonnet-5-5` throughout.

```
salon measure --build 122afc55afe5 --build f9f25635a902 --build 80255b9ccac3
salon measure --build 815c45510e10 --build b0d779b70678
```

The second command measures the two baseline builds after the fall. It now gives 60 attempts, where
the baseline had 51, because `b0d779b70678` ran more tasks after the baseline was taken.

| Figure | Whole baseline | Two builds after the fall | Brief rule |
|---|---|---|---|
| Attempts | 145 | 60 | 73 |
| Compressed | 50 | 2 | 1 |
| Characters read per attempt | 184,147 | 53,861 | 40,928 |
| Whole-file share | 75.9% | 36.3% | 38.6% |
| Reread after compression | 72.1% | 27.5% | none read |
| Read files named in the brief | 33.8% | 46.7% | 63.7% |
| Changed files named in the brief | 40.4% | 52.6% | 74.1% |

By size band, the two builds after the fall and then the brief rule. A band with fewer than 20
attempts is weak evidence.

| Changed files | Attempts | Compressed | Characters per attempt | Whole-file share | Read files named | Changed files named |
|---|---|---|---|---|---|---|
| 1 to 2 | 6, then 9 | 0, then 0 | 26,492, then 27,321 | 28%, then 44.5% | 56.7%, then 58.8% | 75%, then 86.7% |
| 3 to 5 | 20, then 22 | 0, then 0 | 39,147, then 25,702 | 54.5%, then 38.1% | 50.8%, then 70.5% | 73.1%, then 88.4% |
| 6 or more | 33, then 40 | 2, then 1 | 68,582, then 54,189 | 31%, then 38.3% | 44.8%, then 62.2% | 47.6%, then 70.3% |

### Which tasks had a brief written under the rule

A build that holds the rule also runs briefs written before it. The tasks were sorted by when their
plan's document was first committed, against 2026-12-23 18:48, when the first of them started. The
coverage here is a separate count: the files the first attempt reported as changed, and whether
each path stands in the task's description.

| Where the brief came from | Attempts | Changed files named in the brief |
|---|---|---|
| A plan first committed after the rule: SAL-PL-68 to SAL-PL-76 | 55 | 78.6% (346 of 440) |
| An older plan: SAL-PL-66 and SAL-PL-67 | 12 | 83.3% (55 of 66) |
| No plan | 6 | 34.6% (9 of 26) |

### What it shows

- Briefs name more of the files than they did, in every size band.
- **It does not show that the rule caused this.** The two plans written before the rule did as well
  on the same builds. That group is small, and is two plans only.
- Reading per attempt fell in the two larger bands and not in the smallest.
- It says nothing on compression, which had almost ended before the rule, or on rereading.
- The builds, the tasks and Claude Code changed as well as the briefs. These are associations.
- Tasks with no plan have the poorest briefs, on 6 attempts only.

### What it means for file overviews

`SAL-PL-60` was planned when 48 of 93 attempts were compressed. An attempt now reads about 41,000
characters, of which about 16,000 are whole-file reads. That is the most that overviews could save
for one attempt, and less in practice, as an overview has a size of its own.

## Output

The totals of the nine builds together. The parts for each build are left out.

```
Measure of the first implement attempts of tasks of the 'reviewed' workflow, 148 in range.
Time used for the dates: when the task's first implement attempt started, in UTC.
Dates: since 2026-12-18 00:00Z (inclusive), until 2026-12-23 00:00Z (exclusive).
Builds: 24a5a1b7f56d, 3bf3be5cf145, 429d29256ebf, 7b14ab1e42ff, 815c45510e10, b0d779b70678, d0031d65cc18, db030a749ccd, fa339ecc92be
Overview consumption: unrecorded

== Left out of every comparison ==
Unfinished attempts (the log holds no finish): 1
  20261219-0115-reviewed-2 (build 429d29256ebf)
Attempts of no single known build: 2
  20261219-0107-reviewed (mixed builds)
  20261219-0115-reviewed (mixed builds)
Tasks whose records could not be read: none

== Missing evidence ==
Attempts with a gap in the log: none

== Combined: 24a5a1b7f56d, 3bf3be5cf145, 429d29256ebf, 7b14ab1e42ff, 815c45510e10, b0d779b70678, d0031d65cc18, db030a749ccd, fa339ecc92be ==

All attempts: 145 attempts, 50 compressed.
  Reads: 3381 of 2326 read files, 1836 whole-file reads, 0 with no recorded size.
  Whole-file share: 75.9% (20265423 of 26701323 characters, from the attempts' sized reads).
  Characters per attempt: 184147 (145 attempts give every size).
  Rereading share: 72.1% (3448527 of 4784507 characters read after compression; 425 of 643 reads, 0 unsized).
  Read files named in the brief: 33.8% (786 of 2326).
  Changed files named in the brief: 40.4% (563 of 1395).

Compressed: 50 attempts, 50 compressed.
  Reads: 2102 of 1293 read files, 1298 whole-file reads, 0 with no recorded size.
  Whole-file share: 79.9% (15041317 of 18829408 characters, from the attempts' sized reads).
  Characters per attempt: 376588 (50 attempts give every size).
  Rereading share: 72.1% (3448527 of 4784507 characters read after compression; 425 of 643 reads, 0 unsized).
  Read files named in the brief: 25.8% (333 of 1293).
  Changed files named in the brief: 30.1% (211 of 701).

Not compressed: 95 attempts, 0 compressed.
  Reads: 1279 of 1033 read files, 538 whole-file reads, 0 with no recorded size.
  Whole-file share: 66.4% (5224106 of 7871915 characters, from the attempts' sized reads).
  Characters per attempt: 82862 (95 attempts give every size).
  Rereading share: n/a (0 of 0 characters read after compression; 0 of 0 reads, 0 unsized).
  Read files named in the brief: 43.9% (453 of 1033).
  Changed files named in the brief: 50.7% (352 of 694).

Changed no files: 0 attempts, 0 compressed. WEAK EVIDENCE: fewer than 20 attempts.

Changed 1 to 2 files: 13 attempts, 2 compressed. WEAK EVIDENCE: fewer than 20 attempts.
  Reads: 179 of 126 read files, 139 whole-file reads, 0 with no recorded size.
  Whole-file share: 88.9% (1458441 of 1640245 characters, from the attempts' sized reads).
  Characters per attempt: 126173 (13 attempts give every size).
  Rereading share: 58.5% (205550 of 351383 characters read after compression; 20 of 31 reads, 0 unsized).
  Read files named in the brief: 38.9% (49 of 126).
  Changed files named in the brief: 77.8% (14 of 18).

Changed 3 to 5 files: 35 attempts, 4 compressed.
  Reads: 427 of 315 read files, 248 whole-file reads, 0 with no recorded size.
  Whole-file share: 80.6% (2734517 of 3394091 characters, from the attempts' sized reads).
  Characters per attempt: 96974 (35 attempts give every size).
  Rereading share: 91.8% (210523 of 229346 characters read after compression; 18 of 23 reads, 0 unsized).
  Read files named in the brief: 41.3% (130 of 315).
  Changed files named in the brief: 63.4% (90 of 142).

Changed 6 or more files: 97 attempts, 44 compressed.
  Reads: 2775 of 1885 read files, 1449 whole-file reads, 0 with no recorded size.
  Whole-file share: 74.2% (16072465 of 21666987 characters, from the attempts' sized reads).
  Characters per attempt: 223371 (97 attempts give every size).
  Rereading share: 72.1% (3032454 of 4203778 characters read after compression; 387 of 589 reads, 0 unsized).
  Read files named in the brief: 32.2% (607 of 1885).
  Changed files named in the brief: 37.2% (459 of 1235).
```
