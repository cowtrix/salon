# What Nova's documentation agents read

19 December 2026. Follow-up to the [first cost investigation](../docs/salon/tasks/20261219-0115-nova-docs-cost/summary.md).
No agents were run. The figures come from existing Nova task logs and Git objects.

## Separate planning from migration

| Work | Attempts | Input including cache | Cached | Output | Uncached input plus output |
| --- | ---: | ---: | ---: | ---: | ---: |
| NOV-TK-16 to 19, plan | 9 | 3,813,539 | 3,212,607 | 140,918 | 741,850 |
| Same tasks, review | 7 | 3,583,266 | 3,237,309 | 49,512 | 395,469 |
| NOV-TK-20 to 26, implement | 7 | 11,631,273 | 9,738,739 | 155,761 | 2,048,295 |

The last column is before model weighting. See [Spending.cs](../src/Salon.Core/Spending.cs)
and SAL-CN-4. A tool call is not a billing unit. The provider reports usage
for the attempt, so the logs cannot give the token cost of a particular call.

NOV-TK-16 alone accounts for 516,264 of the 741,850 planner tokens in the
last column. The brief covered the shape of the manual and a collection of
93 source files. Five planner attempts included two questions and a return
from review. The other three tasks used 60,032 to 92,080 each before review.
The planners read documentation in all 44 file reads. None of the four tasks
logged a session compression. For broad plans, settle the inventory and
choices early and measure how much must be read again after each answer.

## Migration writers

For the seven implement attempts, join completed calls to starts by sequence
in each task's events.jsonl. Count the characters reported by the file tools
in build 429d29256ebf. Exclude reviews and separate the other ten completed
calls from the file retrieval totals.

| Tool | Calls | Characters returned | Median characters |
| --- | ---: | ---: | ---: |
| read_file | 364 | 3,228,179 | 7,757 |
| search_files | 394 | 483,069 | 368 |
| list_files | 41 | 181,342 | 2,944 |

All seven writers compressed their context, once each and twice for NOV-TK-25.
For each repeated path and part in an attempt, look for edits or compression
since the preceding read. Of 61 repeats, 59 followed compression without an
intervening edit, returning 614,840 characters. One followed an edit, one
neither. This association does not establish why the model reread a page.
Caching the file on disk would still send the text back into context.

### Larger pages

SAL-TK-579 proposes about 60,000 characters per page. Fetch each read path at
the implement attempt's base commit. Exclude one read after an edit. All 363
other lengths matched the original 16,000-character slices and part headers.
Map each requested interval to the 60,000-character pages covering it. Count
a shared page once per task, path and occurrence of the original part, so a
second pass can still fetch the same text.

| Page size | Calls | Characters |
| --- | ---: | ---: |
| Observed 16,000 | 363 | 3,225,841 |
| Modelled 60,000 | 301 | 3,764,722 |

That is 17% fewer reads and 17% more text. This is a coverage model, not a
prediction of model choices or spend. Larger pages help sequential reading.
Keep full-document reading available explicitly and measure the effect of
changing the default separately from any new search behaviour.

### Finding a passage

[StepFiles](../src/Salon.Engine/StepFiles.cs) already searches the step's
allowed snapshot for case-sensitive literal text. Results give path, line
number and up to 100 characters either side on the same line. A call cannot
ask for the next few lines. Of 394 searches, 280 occurred in runs of four
or more consecutive searches. Only three repeated an identical query and prefix.

107 search responses were 49 characters, the size of the Windows partial
snapshot warning alone. Treat these as inconclusive. In a cross-check against
the base revisions, ten queries had only case-insensitive hits and four had
exact hits under the prefix. This check covered tracked .cs, .md, .json,
.shader, .hlsl and .txt files up to 2 MiB without NULs. Earlier edits, the
snapshot limits and the different file sets prevent exact reconstruction.

Of 213 core and Unity page reads, 53 contained a matching literal of at least
four characters from a search covering the path in the preceding ten completed
calls. Only 23 had a unique occurrence in the file. The 53 pages returned
561,912 characters. A 2,000-character window per read would return at most
103,614 characters before metadata, if each window sufficed. The logs cannot
say whether a short passage answers the question. Line numbers matter where
a signature, heading or identifier repeats.

## Proposed first experiment

1. Extend the existing read_file tool with a bounded range from a line number,
   or after a literal anchor. For example, `read_file(path, after="...", count=2000)`.
   Keep part reads compatible. On ambiguous matches return candidate line
   numbers or accept a starting line. Include the actual range and a continuation
   position. Distinguish no match, partial search and end of file.
2. Give search_files optional context lines, a result limit and a compact
   list of literal alternatives. Merge overlapping windows. Preserve the
   existing snapshot, per-call output bound, diff access and visibility of
   author edits. Do not expose a shell or bypass file restrictions.
3. Update the MCP descriptions and PromptBuilder together. Encourage one
   narrow search with context for a fact and whole reads for source documents
   being migrated. Keep search and list limits independent of read page size.
4. Compare the same frozen tasks with the same model and instructions across
   the current baseline, larger pages alone and targeted reads. First verify
   range boundaries, repeated anchors, Unicode, edits and permissions without
   model calls. For any later paid comparison, record uncached input plus
   output, cached input, compression, retries and review findings separately.
   Reject savings that omit source claims or weaken evidence.
