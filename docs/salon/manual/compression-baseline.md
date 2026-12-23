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

No change is found. This was looked for in the committed task and plan records, without a
diff: the step had no git. What follows is what the records show and do not show.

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

**What the records put in the window.** The window is at most three days: from the record of
`7b14ab1e42ff` to the base of `815c45510e10`. What landed in it, by the records, includes SAL-PL-55
steps b to f, SAL-TK-627 (UTF-8 output), all of SAL-PL-56 (ended 2026-12-19T23:35Z), SAL-TK-638
(fork answers give the Desk a turn), SAL-TK-639, 640 (the planner's `plan.md` and `review-plan.md`
texts), 641, 647 (Desk status and friction for compressed sessions), 648, 649, SAL-TK-650 (ended
2026-12-21T00:42Z) and SAL-PL-57 (2026-12-21T10:49Z, the Desk's `step_evidence` tool and the
evidence dialog). The briefs of 627, 638, 640, 641 and 647 do not touch how an implement step reads
files. The others were not found to name `StepFiles`, the size constants, the logging of reads in
`StepTools`, the implement agent's texts or the Claude Code provider. A commit made by hand leaves no
such record, so the records cannot rule one out. This reading is likely and not proven.

**Candidates weighed.**

- *Reads moved to an unlogged tool.* Not supported. `ClaudeCommand.Arguments` passes `--tools ""` and
  allows only `mcp__salon__*` tools to a step. If reads had moved, compression would not have
  fallen with them, for the provider logs it. Both fell, so the fall in reading is likely real.
- *The size constants or the reading text.* `Part` is 16,000 characters. Guidance to search first
  and read by line or heading was in `file-readers.md`: SAL-TK-579 was declined as superseded by
  hand work on targeted reads. The records do not date that work. It may belong to the earlier fall
  of the whole-file share, from 100% to 58%, between `429d29256ebf` and `d0031d65cc18`, and not to
  the fall at `815c45510e10`. The file overviews of SAL-PL-60 are not built, and the
  baseline says overviews are not recorded.
- *Task mix.* Possible, and not checked. Most steps of SAL-PL-57 were marked large, and the tasks
  after the fall may differ. The tasks changed somewhat fewer files, which alone is unlikely to
  explain a fall of four to six times. The records do not show the size of each attempt by build.

**What a person with git would check.** `git log --stat db030a749ccd..815c45510e10 -- src/` and
`815c45510e10..b0d779b70678`, then the diffs of `StepFiles*.cs`, `StepTools.cs`,
`McpToolServer.cs`, `src/Salon.Core/Texts/` and `src/Salon.Providers.ClaudeCode/`. Then
`salon measure` for the two builds by size band, as the baseline already does for the whole range.

**Whether compression returns.** It cannot be said. If the cause is a change in how files are read,
it returns only if that change is undone. If the cause is smaller tasks, it returns when large
tasks do: attempts that changed 6 or more files were compressed 44 of 97 times in this range.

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
