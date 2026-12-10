Your work conflicts with `{{branch}}`, the branch of plan `{{plan}}`, in: {{files}}. Salon began to merge the plan's branch into your work, and your worktree contains the unfinished merge. Where the two sides differ, each conflicting file contains both sides:

- your side, after a line that begins <<<<<<<
- then a line =======
- then the side of the plan's branch, which a line that begins >>>>>>> ends

Change each conflicting file so that the file keeps what both sides meant. Leave none of the three marker lines in a changed file. Where one side deleted a file, the file has no marker lines. The file is there as the other side left the file. The other changes of the plan's branch are merged already. Your work may need changes to fit the other changes. Do not run git. Salon finishes the merge.
