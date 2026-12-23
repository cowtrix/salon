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
