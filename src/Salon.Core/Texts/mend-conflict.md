Mend the merge of {{into}} into {{branch}}, the branch of plan {{plan}}. The two branches changed the same lines of: {{paths}}.

Your worktree contains the merge, which is begun and not finished. Where the two sides differ, each conflicting file has both sides:
- the plan's side, after a line that begins <<<<<<<
- then a line =======
- then the side of {{into}}, ended by a line that begins >>>>>>>

Change each conflicting file so that the file keeps what both sides meant. Leave none of the three kinds of marker line in a file. A file that one side deleted has no marker lines. Such a file is there as the other side left the file. Do not run git. The merge is finished when your changes are reviewed.

Name a plan's step by its full address, such as `SAL-PL-5f1a`.
