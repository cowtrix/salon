---
task: 20261219-0115-reviewed-2
address: SAL-TK-579
workflow: reviewed
stopped: provider limit
started: 2026-12-18T14:16:01Z
ended: 2026-12-18T14:29:13Z
branch: sal/tk-579
base: 2b60c78a4209223ebd8a91264fbc22f2b2015f1b
tokens: 40819
by-model: claude-sonnet-5-5=40819
budget: 0
---

# Task 20261219-0115-reviewed-2

## Task

> read_file gives a whole text file at once up to a much larger size
>
> `read_file` (src/Salon.Engine/StepFiles.cs, `Part = 16_000`) gives a text file in pages of 16,000 characters. A step reading a long document makes one call a page, and each call sends the whole conversation to the model again. Nova's migration steps (NOV-TK-20 to NOV-TK-26, 2026-12-18) each made 108 to 126 tool calls and used 1.0M to 2.6M input tokens; up to 18 calls in a step went on reading later pages of plan documents of 40 to 70 thousand characters.
>
> What is wanted:
> - `read_file` gives a text file whole where it is up to about 60,000 characters (choose the figure and say why in your last message: about 15,000 tokens, well under a step's compression point). Above that it pages as now, at that larger page size, and says which page it gave and how many there are, as now.
> - A step may still ask for a given page.
> - What `read_file` tells the agent about pages, in its description or in salon's texts (src/Salon.Core/Texts/), is brought in line.
> - Nothing else about what `read_file` refuses (binary files, file and total limits) changes.
>
> Tests on the first tier: a file under the size comes whole in one call; a larger one in pages of the new size, the last page shorter.
>
> Concepts and manual: if a manual page or concept says how `read_file` pages, give the words it should now say in your last message under "Concepts". Do not write docs/salon/concepts/** or docs/salon/manual/**.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|

## Tool calls

- implement attempt 1: `read_file` 6, `search_files` 12

## What the human did

- declined the task: Superseded by direct work on targeted reads, optional whole files and search context. Larger default pages returned more text in the Nova replay.

## Friction

None the log has.
