---
task: 20261215-1645-plan
address: SAL-TK-421
workflow: plan
stopped: escalated
started: 2026-12-15T05:45:10Z
ended: 2026-12-15T05:47:54Z
branch: sal/tk-421
base: 5338cf2a425d82e29e7eb72b696c1ceab7baf783
tokens: 14878
by-model: claude-sonnet-5-5=14878
budget: 0
---

# Task 20261215-1645-plan

## Task

> Plan the work that the person's live usage notes ask for, in `docs/Ongoing Usage Notes.txt` (read it first; the first three small faults under "Command Bar" and "Right sidebar" are in another task and are not part of this plan: the doubled "is answering" text, the "Files changed@if" heading, and the token count of a running agent).
>
> What the plan is to settle, with the person, after reading the code:
> - Plane view, dependency links: not drawing a link that is complete in the repository scene; keeping the direction of a link readable where the arrowhead is hidden behind the target (arrows along the line, a texture or an animation); and external links in the plan scene drawn with curves or right angles in place of straight lines.
> - Selecting an owner widget in the plan view, or the Desk gizmo in the repository view, opens the conversation with that agent. And one consistent mark for a persistent agent, in place of the person icon in a circle.
> - Dependency construction: where step C waits on A and B waits on A, C also waiting on B is redundant. Whether the plan check (`Plans.Check` in `src/Salon.Core/Plans.cs`) should refuse or only name such a wait, how it treats choices and gates, and what salon tells planners.
> - Left bar: the build number when the bar is collapsed (keep the command bar and top toolbar the same either way); a separator between the views (all repositories, spending, friction) and the repository list; and where the resource monitor should live (a floating popup in the top toolbar was suggested).
> - Right inspector: the agent transcript (tool calls collapsed as Claude Code does, text reflections as the main reading, a scroll view with a maximum height, a search filter, and scrolling to the bottom); the files changed and the write scope joined in one widget drawn as a directory tree, for scope and for diff; agent roles shown as one descriptive word, with the longer description behind it; the repository view's "Latest changes" list drawn as a structured source-control history; and "Notes for the owner" opened in the long-text modal.
>
> The plan orders these into steps that each fit one task, names which share files (`src/Salon.UI/**`, `src/Salon.UI/wwwroot/*` especially) so that they are ordered, and drops or defers what the person does not want. Ask the person which of the items they want first and which they do not want. Where an item is a matter of taste (the mark for a persistent agent, the link texture), the plan decides it with the person and does not leave it to the step.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | failed: The notes file `docs/Ongoing Usage Notes.txt` is not in my worktree or the scratch folder. Nothing in the repository mentions it, and `docs/` holds no .txt files. The file is probably untracked or git-ignored, so salon did not copy it into the worktree. Without it I don't know the person's actual items, and the task rests on them. To fix this, commit the file, for example as `docs/salon/notes/ongoing-usage-notes.md`, or paste its text into the task description. Then rerun the plan task. | 14878 |  |

## Escalations

- plan: Cannot be done as asked: The notes file `docs/Ongoing Usage Notes.txt` is not in my worktree or the scratch folder. Nothing in the repository mentions it, and `docs/` holds no .txt files. The file is probably untracked or git-ignored, so salon did not copy it into the worktree. Without it I don't know the person's actual items, and the task rests on them. To fix this, commit the file, for example as `docs/salon/notes/ongoing-usage-notes.md`, or paste its text into the task description. Then rerun the plan task.

## What the human did

- declined the task

## Friction

- stopped: plan attempt 1: escalated: "Cannot be done as asked: The notes file `docs/Ongoing Usage Notes.txt` is not in my worktree or the scratch folder. Nothing in the repository mentions it, and `docs/` holds no .txt files. The file is probably untracked or git-ignored, so salon did not copy it into the worktree. Without it I don't know the person's actual items, and the task rests on them. To fix this, commit the file, for example as `docs/salon/notes/ongoing-usage-notes.md`, or paste its text into the task description. Then rerun the plan task."
- waited: plan attempt 1: the escalation stood 2 min until it was acted on
