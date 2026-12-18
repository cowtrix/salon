# Salon: design exploration

Status: exploration, nothing decided. Dated 2026-11-24.

Inputs: the four design avenues raised on 2026-11-24, and the prior-art research in
`reports/Multi agent coding orchestrator lessons.md`. `agent-council-spec.md` is treated as a
source of ideas, not as the target.

Claims marked **[research]** come from that report (figures were not re-checked against
primary sources). Everything else is design reasoning and should be read as a proposal.

## 1. What salon is

Salon takes a task and runs a workflow that fits it. The workflow may be one cheap agent, or a
full plan / implement / test / review pipeline, or anything between. The "council" becomes one
template in a library, not the product.

The central design tension: the goal is workflows designed on demand, but the research's
strongest negative finding is about LLMs that orchestrate at run time. They skip steps, do the
work themselves, and judge their own checks **[research]**. A model allowed to calibrate its own
review effort skipped mandatory steps **[research]**.

A product that does put an LLM in charge at run time bears this out. Orchestrator.inc's
agent-orchestrator, read 2026-11-29
(`research_notes/Multi agent coding orchestrator lessons/orchestrator_inc_agent_orchestrator.md`),
keeps its conductor from implementing only by prompt text: "Never ever make code changes
directly in the orchestrator session." Nothing in its code decides how work is split, and
nothing caps its workers or what they spend. Gas Town went further and gave its merge to an
agent: its Go merge loop, with gates and checks, was removed in December 2025 in favour of a
prompt. That agent merges anyway on a failure it judges "pre-existing", and 46 later commits
mend pre-existing failures on its main branch. The fixes that held were made in code; those
made in prompts did not. (`gastown_and_beads.md` in the same folder.)

Proposed resolution: **a model designs the workflow; code validates and runs it.**

| Part | Kind | Job |
|---|---|---|
| Designer | LLM | Reads the task, emits a workflow as data |
| Validator | Code | Rejects any workflow that breaks an invariant |
| Driver | Code | Runs steps, counts loops, enforces scopes and budget, runs checks, commits |
| Providers | Adapters | Run one agent step each; output treated as untrusted |
| Event log | Append-only file | Single source of truth for state, audit and the GUI |
| GUI | Projection of the log | Shows the task, carries human decisions back in |

Flexibility lives at design time. Once a workflow is accepted, the task is deterministic in its
sequencing, even though each step's content is not.

### Workflow as data

A workflow is a graph of steps. Each step declares:

- role prompt and output schema
- optionally a title of one word, which the page shows in place of the role prompt and no agent
  is told
- provider and model selector (for example "cheap", "strong", "different from step X")
- inputs, as references to named artifacts from earlier steps
- read scope and write scope
- gate that follows it (none, automatic check, human)
- loop limit, if it sits in a retry loop

### Invariants

The validator enforces a small set of rules no designed workflow can drop. Candidates:

1. Any step that can change behaviour is followed by verification the author did not produce.
   For a task judged side-effect free, that verification is a short confirmation by the
   orchestrating agent, not a full review (see "Unverified work" in section 4).
2. The verifier's model differs from the author's model.
3. A step never has write access to the checks that judge it (tests, acceptance criteria).
4. The driver, not an agent, runs tests and reports the result.
5. Every loop has a limit, and hitting it escalates to the human.
6. Humans merge. (Changed 2026-11-27: a human's approval at the last gate is the decision
   to merge, and salon carries it out. See "an approved task is merged" below.)

Rules 3, 5 and 6 have direct support **[research]**. Rule 4 answers the "orchestrator runs and
judges its own checks" finding **[research]**. Rule 2 is the stated project principle; see the
caveat in section 5.

### How free is the designer?

Three levels, in increasing risk:

- **A. Pick a template.** Designer chooses from a fixed library and fills parameters.
- **B. Compose from a step library.** Designer assembles vetted step kinds into a new graph.
- **C. Free-form.** Designer writes new roles and prompts per task.

Proposal: build A first, design the data model for B, treat C as an experiment. All three pass
through the same validator, so the level can rise without touching the driver.

**Decided 2026-11-28** (`plans/done/desk_workflows_plan.md`): the Desk is not held to templates. The
human: "the desk should be aware of the workflow components and seek to construct them either
from that set of templates, or from scratch, depending only on the suitability to the task at
hand." The validator's rules are what holds, so they are completed first.
And of the steps themselves: "what each step is defined as should be these hard logic gates
[...] The Desk only assembles them, and for most tasks the templates should be sufficient."
This is level B: the steps are salon's, the assembly is the Desk's.

Built 2026-11-28: an assembled workflow is held to its own rules twice, once when it is
built and again when a task starts from it, against the repository's configuration as it is
then. The rules are `Assembly.Hold(Workflow, SalonConfig)`, one definition that `Assembly.Build`
also uses: at most 12 steps; loop limits at most 5; an author names at least one territory (here
the name of one of the repository's `scopes` in salon.json, not a plan's territory) and
a non-author names none; every territory named exists in the repository's `scopes`; a check
step only where the repository has checks; each step's write scope is exactly the paths of its
territories, and its checks exactly the repository's (only a check step has any). A workflow is
known to be assembled by a flag, `Workflow.Assembled`, set by `Assembly.Build` and kept in
workflow.json, not by its id. `ConfigLoader.RequireAtStart` runs `Hold` before the validator and
preflight, and a broken rule refuses the start with a `SalonSetupException` naming every rule
broken, before any branch or folder is made. The repository's own workflows, the built-in
templates, and a workflow file given to `salon task` without the flag are not held to these
rules. A task that has started is not held again: `Driver.Open` applies only the validator and
preflight to the workflow recorded in workflow.json. A task of no plan therefore keeps the write
scopes recorded there even if the repository's scopes have changed since. In a task of an
approved plan, the plan's territory takes their place (section 2, point 10). Why the second
hold: the assembler cannot loosen a rule, and what was true when the Desk proposed may not be
true at start (the territories or checks in salon.json, or the file itself, may have changed).

## 2. Plan documents

### The convention as practised

Reference: the `autobattler` project (`CLAUDE.md` "Planning documents", `docs/plan/`,
`.claude/commands/verify-plans.md`). About 70 active plans and 45 finished ones.

- One file per feature, `docs/plan/<feature>_plan.md`.
- Sections in use: Goal, Current state, Design, Alternatives considered, Steps, Stretch,
  Decisions. Small plans carry only Goal, Steps and Stretch.
- Steps are a checklist. Each maps to verifiable code state, not an intention. Done steps are
  ticked and annotated in place with what was built (symbol names, dates, caveats).
- The plan is opened before anything multi-file, multi-concept or multi-session. It is kept
  current as work lands, because it is what survives context compaction.
- When every **required** step is done, the file moves to `docs/plan/done/`. Stretch items never
  block that.
- `/verify-plans` audits this independently: one read-only agent per plan checks each step
  against the code with evidence, the plan moves only if all required steps verify, and
  uncertain means not complete. Stretch items are harvested into `docs/stretch_goals.md`.

### What this changes in the design

1. **A plan is not a task.** Plans are long-lived and many are open at once. A task is one
   execution against a plan: usually one step or a group of steps. Tasks reference a plan and
   step; the plan does not belong to a task. Tier 3 in section 4 is then nothing special: it is
   several tasks against one plan.
2. **The plan is a living document, not a frozen contract.** The spec versioned the plan and
   capped revisions. Practice is to edit it as understanding improves. What needs protecting
   during a task is narrower: the step text the task is being judged against. The driver can
   snapshot that at task start and flag any change to it by the implementing agent.
3. **The plan is the cross-task memory.** Ticked steps with as-built notes, plus the Decisions
   section, already do the job of the spec's ledger. No separate ledger or outcome appendix.
4. **Steps are the acceptance criteria.** "Maps to verifiable code state" is the property that
   lets a blind agent check them. Larger plans already give steps IDs (A1, B1, C1); salon needs
   IDs only where tests or reviews cite a step.
5. **Completion is verified, not self-declared.** `/verify-plans` is already a fresh-context
   verifier with evidence, which is the best-supported pattern in the research **[research]**.
   Salon should make it the rule: the implementing step may propose a tick and write the
   as-built note; a separate read-only step confirms it; only the driver moves the file.
6. **Current state and Design are the planning output.** The spec's Explorer and Planner
   artifacts become sections of the plan document, not separate files.
7. **Small tasks get no plan.** The existing threshold (multi-file, multi-concept or
   multi-session) is a ready-made triage rule.
8. **A step's structure is written apart from its text.** A step of a plan with an address
   is written `- [ ] [[a]] {after b, SAL-PL-2c; gate} text`, and may run on over indented
   lines beneath, which salon reads joined as one. A few kinds of indented item are read apart
   instead, each on a line beginning `- ` with any lines indented further than it: a choice's
   options, `Why:` and `Does:` lines, and `Read:` lines in their three forms (SAL-CN-7,
   SAL-CN-10). An item in any other form is part of the text, as before. A step has its label in double square brackets, its
   marks in braces, and no Markdown that dresses text, such as bold, carries any of that
   structure. The human, 2026-12-02: "just not using bold markdown to delimit structured data
   in the text". Plans written in the bold form were rewritten once, and salon refuses that
   form, saying the new one. A title is part of the text: a bold run the text begins with,
   ending in a full stop. It may wrap, and its limit of 40 characters counts it joined.
9. **A task keeps its plan in step with its code.** A task that builds a step ticks it, and
   where it built only some of it, splits the step into parts beneath it and ticks those it
   built. It does this through salon's `plan_step` tool, not by writing the file. The human,
   2026-12-02: "The code and the plan must change in lockstep." A part is one level under
   its step, `SAL-PL-1c.2`, and the parts together say what the step said. `{by SAL-TK-7}`
   beside a tick is state, written by salon: what the task did is in its summary, not in the
   plan. The change is held by what it is, ticks and splits of the task's own steps, and the
   reviewer judges it. `plans/done/plan_step_tool_plan.md` has the rest.
10. **A plan's territory is what its tasks may write.** Changed 2026-12-04, SAL-TK-184. The
    plan's document names the territory in a line of its own, `Territory: src/**, tests/**`,
    and approving the plan grants it. In a task of an approved plan, a step that may write
    anything may write every path in the territory: the territory takes the place of the
    step's own write scope, and does not only narrow it. A step that may write nothing still
    may not. Protected paths are refused, and the plan's own document is held to point 9,
    whatever the territory says. A task of no plan, which includes one that builds steps of
    a plan not approved, is held to its workflow's scopes.
    - The task keeps the territory it started with. The driver applies it when the task
      starts and when it is opened again (`Step.WithinTerritory`,
      `Workflow.WithinTerritory`). workflow.json is kept, and validated, with the
      workflow's own scopes.
    - Whether a step is offered `build`, `test` and `report` is judged by the territory.
      They are not offered to an author that may write only under `docs/`, nor to a
      verifier of nothing but such authors.
    - A plan's task, a mend too, is refused at its start where its territory reaches past
      documentation, an author of its workflow may write files, and no check runs between
      that author and its review (`Validator.ValidateWithinTerritory`). It holds for a
      built-in, a repository's and an assembled workflow alike. Any check step counts, so
      `plan`, with its `plans` check, passes on any territory. A plan whose territory is
      documentation only still takes `docs`. A task already started is not refused when it
      goes on.
11. **An approved plan is read from its branch.** Changed 2026-12-05, SAL-TK-205. Its tasks
    are merged there, so the checkout's copy falls behind. Until it ends, by being declined
    or by its last gate landing, an approved plan's document is its branch's. Every other
    plan's is the checkout's.
    - `salon plan check`, an approval, a change to an approved plan and the page's view of a
      plan not approved read plans so (`CurrentPlans` in `Salon.Engine`). The `plans` check
      of a task reads the plans of its worktree, and a budget is worked out from the
      checkout's.
    - A plan is approved as it is committed where the repository stands. That is asked of
      the plan named, of `salon.json` and of each plan it needs that is read from the
      checkout, not of the checkout's copy of one read from its branch.
    - Where a plan's log, branch or document there cannot be read, `salon plan check` says
      so, checks the checkout's copy where there is one and names none of its steps as
      running side by side. A plan that needs it is not approved or changed, and the page
      lists that among what its approval would be refused for.
12. **A rule added later binds new approvals and changes.** Changed 2026-12-05, SAL-TK-206.
    The human, 2026-12-04: "A rule added later should bind new approvals and changes, not
    hold approved plans."
    - A plan whose approval is recorded, ended since or not, is not refused for a rule about
      that plan alone (`Plans.Check`), whether `salon plan check`, the `plans` check or the
      approval of a plan that needs it reads it. The `plans` check asks the logs under the
      repository's root, since a worktree's are not current.
    - What plans are refused for together (`Plans.CheckTogether`), such as a circle through
      two of them, binds approved plans too.
    - Two rules are about how a plan stands before approval, and ticks made later would break
      them, so neither `Plans.Check` nor `Plans.CheckTogether` holds them against a plan that is
      approved or finished: a choice whose waits are all ticked or are only other such choices,
      and a `Does:` step that does not exist, is ticked or is of an approved plan. A change to an
      approved plan is still held to the second for each `Does:` line it adds. Nor is the first
      held against what a task or a change writes into a plan, or a tick could be refused.
    - A change to an approved plan is refused for what it adds under today's rules, told
      apart by the kind of problem and the step's letter, against the plan's document as it
      stood on its branch. A document that holds the change already adds nothing.
    - A plan not approved is held to every rule, as is one whose log cannot be read.
13. **A landing's checks are let finish.** Changed 2026-12-05, SAL-TK-207. At a gate, the
    plan's branch takes the repository's branch in before the landing's checks.
    - While those checks run, a run of a failed one again included, nothing is taken in
      where each of the landing's checks ignores every path the taking in would change
      (`ignores` in `salon.json`; a check with none reads everything). The run ends, and a
      later taking in carries what passed. Where the landing passed, its gate is shown and
      the taking in waits for the approval.
    - Changed 2026-12-14, SAL-TK-378. Where the server gives the plan an owner, a gate that
      passed is first held for one turn of the owner, who may add to it (`show_at_gate`). It
      is shown when that turn ends, fails or cannot be given. Nothing is taken in meanwhile.
    - A path that any one of them reads is taken in at once, which stops the run. A run of
      a failed one again is not stopped, but passing then shows no gate. Nothing is held
      back where the paths or the configuration cannot be read, or the two branches
      conflict.
    - A run whose process is gone holds nothing back.
14. **The page writes a plan's address once.** Changed 2026-12-05, SAL-TK-216. A plan's
    first `#` heading is its title and need not hold its address, which the page writes
    before the title; the planner is told to leave it out. Where a heading opens with the
    plan's own address and then a colon or a dash, the page leaves both out of the title.
    Another plan's address stays, as does one written anywhere else or with neither after
    it. No plan is refused for its heading, and the document is not changed.
15. **The person marks a human step done.** 2026-12-05, SAL-TK-220. `salon plan done <step>
    [--note <text>]`, or the button on the step on the page, marks a human step or part. No
    agent has a tool for it. It is refused, with nothing recorded, for a step that is not
    human, is dropped or ticked, or comes after something not done. The plan's log records
    the step, who, when, command or page, and the note.
    - Salon ticks the box in a commit of its own: on the plan's branch while the last gate
      has not landed, after that on the repository's branch. It is refused where the branch
      cannot take it without touching other work: the plan's branch is checked out, the
      document is not where it was, or a change to it is not committed.
    - A tick on the plan's branch moves it. A landing shown or approved is withdrawn, and
      checks under way are dropped as for any moved branch; the checks run again. A reverted
      landing sets the branch back, so the marks made since the last landing no longer count.
    - A plan has **landed** once its last gate has. That ends its owner and every change and
      meets what other plans wait on. It is **finished**, and folded away, once no human step
      is left neither ticked nor dropped. A human step may follow the last gate. A tick made
      by hand on the repository's branch counts too. A landed plan that still waits is not
      offered "Decline".
    - The summary written at the landing has the outcome `landed` and names the steps that
      waited then. It is not rewritten when they are marked.
16. **A step waits for its choices.** 2026-12-14, SAL-TK-374. A step that waits on a choice,
    directly or through other steps, starts only once the choice is answered, and is told no
    other choice.
    - A choice not written at a gate is asked once everything it waits on is done. It is
      answered with `salon plan answer`, and the answer may be changed until a task has begun
      on a step that waits on it. A choice changed since it was answered has no answer.
    - The answer is written to the plan's log alone. The next landing's commit ticks the
      choice and writes the answer into the plan's document.
17. **A step does not wait twice for the same thing.** 2026-12-15, SAL-TK-423, choice 13,
    option a, Refuse. The human, 2026-12-15: "Consider steps A, B and C. If C is dependent on
    A, and B is dependent on A, then it is redundant (even if perhaps correct) that C also
    depend on B."
    - `Plans.Check` refuses a step written `after` a step of its own plan that it also reaches
      through another of its written waits: where C is `after A, B` and B is `after A`, C's wait
      on A is a `RedundantWait`.
    - Exempt are gates, choices, dropped steps, waits on other plans or tasks, and any path
      through those. No wait is inferred between a split step and its parts, though a part's own
      waits are examined.
    - It is held as item 12 holds a rule of one plan: a plan not approved is refused for it, an
      approved plan is not, and a change to an approved plan is refused only for the waits it
      adds (`Plans.Brought`).

Where plans and task state live is proposed in section 8.

## 3. GUI

The GUI should be a pure projection of the event log, with a narrow channel back. That keeps
the engine usable headless and makes replay of any past task free.

What it shows:

- **Task graph.** The workflow as nodes, with live state per step (waiting, running, passed,
  failed, escalated) and which model is on each.
- **Step detail.** Streaming transcript, tool calls, one tree of the write scope and the
  files touched, tokens and cost. The transcript is the main reading of an attempt and is
  shown without opening anything; a report stands before it only where it asks something of
  the person, and after it otherwise. In the transcript the agent's text is the main reading
  and each call is one collapsed line; it scrolls in a view of its own that follows the newest
  entry, and it can be searched. A call to the agent's own tools opens to its input: no
  output of it is recorded. A call
  or a check that waits for the machine shows "Waiting for resources", its place in line and
  how long, as waiting and not as failed; a call answered that it still waits shows "Still
  waiting".
- **Tabs own a task's body.** A task, one of its steps and one of its attempts are one view:
  above the tabs only the head, the toolbar, the facts and what needs the person, and nothing
  after the open panel. The tabs are Step, Workflow, Brief, Budget, Change and Records, and
  each thing is in one of them, so that a long brief or graph moves nothing else. Step opens
  for a new selection; the tab is the view's own, so an update of the feed leaves it. What the
  reader did in Step (attempt, search, open calls) is held by the page's session and the
  place in the transcript by its script, since the panel is taken down when another tab is
  shown. The task account is in Records and an attempt's files are in Change, apart from the
  task's diff. Brief shows only recorded texts, each with its source, and says that the whole
  prompt is not recorded.
- **Machine.** A button of the top toolbar: how much of the machine's budget is held, how many
  wait, and any problem with the machine. It opens a panel of the commands that hold it, with
  what each holds now of its claim, and those waiting. Escape or a press outside closes it.
- **Artifacts.** Plan, diff, test results, review, rendered side by side.
- **Inbox.** Everything waiting on the human: plan approval, clarifying questions, escalations,
  merge.
- **Conversation.** Chat with the user-facing step only.
- **Budget.** Spend against the task limit, by step and by model.

Constraints:

- User messages are routed only to user-facing steps. Isolated steps (reviewers, spec-derived
  testers) must not receive chat, or their isolation is gone. The user can still *see*
  everything.
- Every human decision is written to the event log like any other event.

Form options:

| Option | For | Against |
|---|---|---|
| Local web UI served by the engine | Fastest to build, best graph and animation tooling, works remotely | Lives in a browser tab |
| Desktop shell (Tauri or similar) around the same web UI | Feels like an app, notifications, tray | Extra packaging; can be added later |
| Terminal UI | Stays in the terminal | Poor fit for a live graph and side-by-side artifacts |

Proposal: local web UI first, desktop shell later if wanted. The engine exposes the event
stream over a local socket; the UI is one client of it, the CLI another.

Changed 2026-11-25 and 26, in `plans/done/canvas_plan.md`: **the page shows salon as a world, and
the task graph is one part of it.** The human: "an infinite scrollable canvas with a graph
network drawn representing the state of salon", "core to the value of the project".

- The page is in three layers. *State*: `WorldView`, nodes (repository, Desk, task, agent,
  attempt, gate, check, board) and links (hands over to, reviews, sends back, talks to,
  spawned), mapped from tasks by one pure function. *Interaction*: one model of selection,
  focus, keys and what is opened out, with the page's addresses and a right-hand column
  that follows the selection. *Skin*: a way of drawing the state. Only a skin knows where
  anything is.
- Two skins exist. The plane: repositories as regions, a Desk at each centre, tasks round
  it, state told by colour, icon and a progress ring. The outline: the same world as nested
  lists. `/` leads to the one last opened. A third, such as a building in cross-section
  with a floor per task, is a new component and one entry in a list.
- The inbox is no longer a list of its own: what waits on the human is a sign on a mark, a
  count on a repository, and the first group under each repository in the outline.
- Conversation is in the command bar (changed 2026-11-27). The constraint above holds and is
  how it is seen: a node says whether it may be talked to, and the bar names a listener only
  for one that may.
  Nothing real may be talked to yet. When a repository's Desk can be (section 16), a
  message to it will carry the power to start work in that repository, which a message to
  a task's agent does not.

Changed 2026-11-26, in `plans/done/plane_second_pass_plan.md`: **the plane is a tree about each
Desk, and detail follows selection.** The human: "a more elastic and conneceted placement
model (i.e. each task has a link to the desk, the hierarchy is shown)", and "this more
detailed view should be gated on selection, not on zoom distance."

- At the plane's top no line runs from a repository's centre to what belongs to it, since the
  repository's circle says so. Lines at the top link one thing to another. Lines inside a
  scene are as they were. A scene draws the links between its parts, and the scene of a
  step, or of a step's task, its links to the steps before and after it. Besides those, the
  skin draws lines of its own between what holds a scene and what is in it: in a task's
  scene, into the first part of its flow and back from the last; in a plan's, into each step
  that comes after none and out from each gate. These are drawn from what sits inside what,
  and are not links of the world. (Changed 2026-12-14, SAL-TK-362; the person: "we should
  drop the lines between the desk and its plans/steps in the plane view, as the repo circle
  already relates that relationship.")
- There are no kept slots and no limit on live tasks. Each thing takes a share of the
  circle, tasks step out over as many rings as it takes, and a region is as large as what
  is in it and the largest fan its tasks could open to. An opened task's parts are drawn over
  the picture, from the task's own place, and take no share of the circle: no neighbour
  moves aside, and no region changes size, for what is opened. The layout is still worked
  out, never simulated, and keeps no history: things move when a task arrives or finishes.
  (Changed 2026-12-01, `plans/done/plane_stable_layout_plan.md`, stage 1: this replaces "An opened
  task takes a wider share for its parts and its neighbours move aside" and "or is opened".
  A task starting or finishing can still move other tasks, since stage 2, kept slots, is not
  built and not decided; the plan says where it stands.)
- Zoom changes nothing but whether labels are drawn. A task shows its parts when it is
  selected, holds the selection or the focus, or is opened with Enter, and the view glides
  to fit it.
- The Desk's mark is labelled, and selecting it says what a Desk is and what its repository
  holds.

Changed 2026-11-26, in `plans/done/task_names_and_intervening_plan.md`: **a task has a name, and
a task that waits can be acted on.** The human: "Agents should be instructed to name tasks
succinctly, and to choose a representative icon", and "Currently "waiting on you" provides
no actual way to retry, iterate or intervene that I can see".

- The first agent of a task is given a tool, `name_task`, and told to call it before
  anything else: a few plain words and one emoji. The call is an event in the log,
  `TaskNamed`. The page shows the name and the icon wherever it showed the first line of
  what was asked, and the task is still found by what was asked.
- **Escalation and a budget stop are places a task waits, not ways it ends.** This changes
  invariant 5 of section 1 in one respect: hitting a loop's limit still escalates to the
  human, and the task then stays open until the human acts on it.
- The human's moves, each an event written by the driver: at a gate, send the work back to
  an earlier step with a note (`GateSentBack`); after an escalation, try again, which gives
  every loop its limit once more (`Retried`), or give up (`GivenUp`); after a budget stop,
  raise the budget (`BudgetRaised`) or give up. A note goes into the prompt of the step
  that runs again, fenced as text from outside.
  (Changed 2026-12-05, SAL-TK-208: only what failed at the end is retried. A task of a
  plan whose every step passed may still escalate at its finish, because git could not say
  whether its work conflicts with the plan's branch or the conflict could not be resolved
  there. That is recorded as an escalation of the finish (`Escalated.OfFinish`). A retry of
  it with no note tries the finish again and runs no step (`Retried.FinishOnly`). Where the
  task was brought up to date since, it runs the steps after the last author instead, from
  the first check among them, or from the first of them in a workflow with no check there,
  so that the reviewers still see what was taken in; a check or review that then fails loops
  as the workflow says. Where nothing follows the last author, or a note is given, the retry
  is as for any other escalation. So is that of marks of a merge left in files, which is the
  author's to mend. No retry of an escalated finish is made while the task's branch has
  moved with nothing recording it, since no step has seen what is on it.)
- A log written before this, where a task was finished the moment it escalated, reads as
  it did, and such a task no longer shows as waiting.
- What an escalation says of files changed and tokens used covers the whole task, and
  `task_status` says the same. (Changed 2026-12-05, SAL-TK-218.) The files are those of
  every attempt that committed, however it ended; the step, attempt and commit are named
  where an attempt that did not pass left work, the latest few of them. What was never
  committed is not counted. The tokens are those of every attempt. A Claude Code session
  that ends without a result reports what its model calls gave, subagents' among them, each
  call once, as a lower bound (`UsageReported.AtLeast`). Where a figure is a lower bound,
  or an agent's attempt reported nothing, the total is "at least" what is known, and where
  nothing is known it is said to be unknown. A process that is killed or cancelled reports
  nothing for its attempt.

Changed 2026-11-27, in `plans/done/cannot_do_plan.md`: **a step can fail without an error, an
agent can refuse, and a running task can be stopped.** A task was given a workflow that
could not write where its work lay; its agent said so, and its step passed.

- An author step with a write scope that ends well and changes nothing has failed, unless a
  step of the task has already changed files: then it passes and the next step runs.
- An author's agent is given a tool, `cannot_do`, for work that cannot be done as asked.
  The step finishes failed and *blocked* (`StepFinished.Blocked`), nothing it wrote is
  kept, and a blocked step escalates at once: no loop runs it again.
- `decline` also ends a task that is running. The process driving it is ended with what it
  started, and the log records an escalation ("Stopped while it ran") and the giving up.
- The Desk is told where each workflow writes and what a blocked task means. It learns of
  an escalation at its next turn, as before.

Changed 2026-11-27, in `plans/done/docs_workflow_plan.md`: **a workflow that writes
documentation, a given-up task shown as given up, and a Desk told when its standing text
changes.**

- `docs` is a built-in workflow. Its author writes `docs/salon/concepts/**`,
  `docs/salon/plans/**`, `docs/salon/design.md` and `docs/salon/README.md`, and no code.
  It has no check: an author whose every write pattern begins `docs/` needs none before its
  review (`Validator.IsDocumentationScope`). A concept ticket is `docs/salon/concepts/<address>.md`.
  In a task of an approved plan its author writes the plan's territory instead, which may
  reach code (section 2, point 10).
- A task the human gave up is labelled so and drawn as failed, with the step it had
  stopped at. A log from before giving up was recorded, ended where it escalated, is
  still drawn as escalated.
- Each turn records a mark of the standing text. A session last given the text under another
  mark, or under none, is given it again, as salon's words.

Changed 2026-11-27, in `plans/done/budget_plan.md`: **a repository's limit for a period, in
weighted tokens, and a page of spending.**

- A model in `salon.json` may carry a weight, what each of its tokens counts for beside the
  others'. A repository may set a limit of weighted tokens for each period; the periods are
  fixed chunks of eight hours from local midnight unless it says otherwise. With no limit,
  cost is not minded.
- What was spent is counted from the logs of the repository's tasks and of its Desk. At the
  limit no task starts, a task stops before its next step on a provider and waits, and no
  Desk turn is given. The human may allow more for the period under way, with `salon allow`
  or on the page; that is kept on the machine. A task that stopped goes on when resumed, once it may.
- A task's own budget is unchanged, and is the most one task may spend.
- The page shows each repository against its limit, and spending by provider and model, by
  repository and by day. It shows what this machine's logs hold.
- `plans/scopes_plan.md` rests on this: a Desk hands work down out of a budget.

Changed 2026-11-27, in `plans/done/where_work_is_plan.md`: **an approved task is merged into the
branch the repository is on.**

- Every workflow ends at a human gate, so the merge follows a person's approval. Once the
  outcome is committed to the task's branch, salon merges that branch into the branch the
  repository's working tree is on: a fast-forward where it can be, else a merge commit,
  unless the person's own git settings for that branch say otherwise.
- A merge is never left half done. One that would conflict is not begun, nor one into a
  checkout with a merge, rebase, pick or revert of its own under way, nor one of a branch that was moved
  after the task ended; git begins none that would overwrite uncommitted changes; and with
  the repository on no branch there is nowhere to merge to. The task is then approved and not merged, says why, and
  waits on the person; `salon merge` or the page tries again, and finds a branch the person
  merged by hand to be merged.
- The merge, or why it was held, is an event of the task. `outcome.md` still records the
  decision and not the merge: it is committed to the branch before the merge is made.
- Built 2026-11-28: on the plane every task ends in a `Merge` node after its gate, joined
  to the gate by a link, and its state is read from the task's merge standing: waiting
  until the task is approved, passed when merged, waiting on the user when held, failed
  when the branch is not to be merged (the task was declined, at a gate or otherwise). It has a spoken name ("Merge into <branch>"), an icon and an entry
  in the key.
- A task approved by a build from before this is not merged when it is approved or
  resumed; `salon merge` merges it.
- A task's branch is named from its address, `sal/tk-5` for SAL-TK-5, and is kept after it
  is merged.
- Work that is not to come back is tagged at the commit the task ended on:
  `salon/rejected/<branch>` for work a person declined at a gate,
  `salon/declined/<branch>` for a task a person declined otherwise. A tag is never moved; where the
  name is taken by another commit, a number follows it. Declined is how a task ended and is in its log; archived is where this machine shows
  it and is nowhere in the repository.
- A person may decline a task that waits on them wherever it waits: escalated, stopped for
  budget, at a gate, or approved with its merge held. Archiving a task that waits asks
  first, declines it, and then archives it.

Changed 2026-12-15, in SAL-PL-32: **one toolbar.** Every act on a task, and on its gate,
merge, agents and attempts, is in one toolbar under the title, the same in the column and on
the task page. The main act is first and the ending act last and apart. A gate offers
Approve, Send back and Decline; an escalated task Retry, Retry with a note and Decline; a
task over its budget the amount to add, Other amount and Decline; a held merge Merge and
Decline; a stopped or stalled task Resume and Decline; a task under way Message, where an
agent can be spoken to, and Decline. A finished task offers Archive, an archived one
Unarchive, and an unfinished one keeps Archive before Decline. A note is typed only after
its act is pressed, and Approve carries none. Decline asks again.

A plan and its step have the same toolbar. A plan not approved offers Approve and Other
budget; a landing at a gate Approve, Send back, Decline and, in a menu, Revert…; a plan out of
budget the amount to add (a quarter of the budget, or what clears what is used, whichever is
more), Other amount and Decline; a running plan Message, Add budget and Decline; a plan with
failed checks Check again; a landing approved and not merged Approve again; a step that is the
person's Complete step. A plan change is decided beside the change, Approve then Decline. A
choice is not answered from the toolbar nor in the column: it is answered in the bar's chat
(below), and Approve stays off while a gate's choice has no answer. Revert replaces "Discard" and the command
`salon plan decide <plan> reject`: it asks with the number of steps that lose their ticks.

Changed 2026-11-26, in `plans/done/bar_and_archive_plan.md`: **one bar for messages and commands,
selection let go by zooming out, and archived tasks.** The human: "A universal
search/command/chat input bar at the top of the screen", "Clicking on the canvas shouldn't
deselect the current node - that should be done by zooming out, or by a "Close" control",
and "Allow archiving, which removes from view unless explicitly searched for".

- The page's header holds one input. A line that begins with `/` is a command (`/find`,
  `/archive`, `/unarchive`, `/view`, `/close`, `/help`); any other is a message to the
  listener, the nearest thing to the selection that may be talked to, which the bar names
  before anything is sent. Plain text is never a search: the bar does not guess.
- The bar is the one place a message is written (2026-11-27; the human: "We've ended up
  with 2 chats, the sidebar and the top bar. We should consolidate, perhaps into the top
  bar"). Focus in it drops a panel that holds the conversation with the listener and the
  commands that apply, as buttons. The panel is not modal and can be pinned. The column
  holds detail and a way to the bar, and no conversation.
- Conversations with agents take place in the command bar and never in the column, whatever
  opens them. Pressing a plan's owner, a Desk's mark or a Specialist's mark selects it, so
  the column shows its detail; where it may be talked to, the press also points the bar at it
  and opens the bar's panel, as the "Message" button does.
  - Built 2026-12-17, SAL-PL-44t: a Specialist is a child of its repository's Desk, drawn
    with the persistent agent mark. Its column is read-only: its goal, plans, progress,
    notes, delegated tasks, reasons, spend and open questions. A question it passed up shows
    in the Desk's conversation as passed by that Specialist.
- Changed 2026-12-16, in SAL-PL-37: **where each item appears: the chat holds what agents ask
  the person.** The human, 2026-12-15: "Feedback to an agent is a conversation, and
  conversations take place in the command bar at the top of the page, never in the right-hand
  column", and the same for what an agent puts to the person, "in the chat window and not in
  the sidebar".
  - *What moves to the chat*, because an agent puts it and waits for an answer, which is a
    conversation: a plan's questions and choices, at a gate and away from it, in the plan
    owner's conversation, the owner being told of the answer (SAL-CN-12); a planning task's
    `ask` and `choose`, in a conversation with the task's agent; a Desk's fork, in the Desk's
    conversation; an escalation that waits on the person, with the act suggested, in the
    conversation of whoever passed it up; a Desk's proposal.
  - *What stays on the page*, because the person reads it or starts it and no agent waits in
    words: a diff, a log, a transcript, an attempt's report, a check's output and a gate's
    `Read:` quotations, which are read, not answered; the toolbar's acts, which the person
    starts unasked, Approve staying disabled while a gate's choice is unanswered; the column's
    detail of an escalation (what stopped, why, the attempts), which is read.
  - *One shape.* Every pending item is drawn the same: a header naming who put it and its
    kind, the body, the buttons that answer it, and a state line. Open has the accent border
    and its buttons. Answered folds to one line with the answer and who gave it. Ended (the
    plan landed or was declined, the choice was dropped, the escalation was answered
    elsewhere, a fork's subject is gone) folds to one line, greyed, with no buttons. An answer
    in words is a reply in the item's thread.
  - *What an answer, an ending and pointing the bar elsewhere do.* An answer calls the move
    the terminal's command calls (`salon plan answer`, `salon answer`), so there is one
    record, and an item answered in either place shows so in the other. An ending changes the
    item's state and nothing else. Pointing the bar at another agent hides nothing and answers
    nothing: each item stays in the conversation of the agent that put it, and a command typed
    in the bar answers none.
  - *The closed bar's sign.* The closed bar shows the count of the listener's open items,
    always, also while a command is typed. Where other agents have open items, it shows their
    total with the first agent's name, and pressing it points the bar at that agent.
    The column keeps a `.waits` button for each open item of the selection, which points the
    bar at its speaker, and its detail.
  - *The Desk has `choose`,* the same tool as a planning task's, with the same rules (two to
    six options, an elevated option has a reason). The fork is recorded in the Desk's
    conversation, the answer is told to the Desk at its next turn as a proposal's decision is,
    and the Desk cannot withdraw it. A fork asks and starts no work: `propose_task` is for a
    task to start.
  - *A Specialist definition is drafted by a proposal like any other* (2026-12-17). It was
    started at once, without asking (2026-12-16, `SAL-PL-44b`). At Nova's first draft that read
    as the Desk approving its own proposal. The person, 2026-12-17: "I think we should remove
    this exception for a standard behaviour of proposals." A `propose_task` naming the
    `specialist` workflow waits for the person's approval as any proposal does.
    The workflow is an author, an independent review and a gate only a person approves. Its
    task changes one `docs/salon/specialists/*.json` file and nothing else, which salon checks
    on the changed paths. Every other task is refused those files, whatever its territory or
    scope. The definition is checked again before landing, against the configuration and
    workflows as committed then. A grant cannot include this workflow. Landing starts no
    Specialist.
  - *A definition's name matches its file's name whatever the case* (2026-12-17). Nova's
    first draft, NOV-TK-9, named `Migration` in `migration.json`, passed its review and was
    refused at landing. The person, 2026-12-17: "we shouldn't be case sensitive around
    filenames at all in order to preserve unix support". Two definitions whose names differ
    only in case are still one identity, and refused. Salon finds a definition by its file,
    never by building a path from the name. Neither the writer nor the reviewer could run the
    check landing applies, so the mistake cost a round; they should be able to.
  - *A Specialist's plan settles the shape of its work* (2026-12-18, SAL-TK-536). Work that
    spans several tasks starts with a plan that says what will be made, where it goes and how
    the person will judge it, and the person approves that at the plan's gate. When its tasks
    stop moving its objective forward, the Specialist stops dispatching and changes the plan.
    A definition's goal leaves the shape of the work to the Specialist's plans unless the
    person has settled it. Seen in Nova's Migration, which massed notes into one
    `manual/design.md`; the person, 2026-12-17: "It's just dumping things into design.md and
    migration.md, with no real rhyme or reason." The standing text stays general; the person,
    2026-12-18: "They should be flexible in how they can be defined". What is particular to
    one Specialist goes in its definition.
- A press on the empty plane selects nothing and clears nothing. Zooming out until the
  selected thing would fit the view twice over steps the selection out to what holds it.
  The column carries the way down to the selection and a Close.
- A repository's region is a circle. The plane has a key to its marks and signs. Links
  between the same two marks each take their own path.
- Changed 2026-12-15, `plans/SAL-PL-35-*.md` step a: a link's direction is shown by small
  static arrowheads repeated along its path, since the end marker hides behind its target and
  an animation does not show in a still picture or with reduced motion. At the top a complete
  link is not drawn; in a scene it is dimmed and keeps its arrowheads. An external link of a
  plan's scene is a bezier bending away from the marks it would pass, and straight where none
  is near.
- Changed 2026-12-17, SAL-PL-41f: arrowheads stand further apart, and are laid out from the two
  ends of a link rather than at the middles of equal parts. The human, 2026-12-16, of two tasks
  in sequence: "it would be better to just have the two chevrons at the start and end in that
  case." The first stands past what its mark draws, the name under it included, since a head
  under a name is not seen. The room a name takes is taken as at the zooms that fit a plan;
  far further out, where names are drawn larger, one may cover the first head.
- An archived task is in no list, count or skin, and is found by `/find` or its own
  address. Which tasks are archived is this machine's fact about what it shows, kept in
  `archived.json` in the data folder; nothing in a repository is written, and a task's log
  does not know of it. A running task cannot be archived. A Desk's list of tasks leaves
  archived ones out and says how many; `task_status` opens one by its id and says it is
  archived (changed 2026-11-27: a Desk told of a task it dispatched could not open it).

Changed 2026-11-26, in `plans/done/chat_plan.md`: **a conversation holds widgets as well as
messages.** The human: "A bottom-up format is standard, and it needs to
be capable of rendering mcp-driven widgets like threads and choices."

- A widget is the record of one call an agent made to one of salon's conversation tools. The
  page draws it by the tool's name, as something to act on, and the human's response is the
  call's result. Two tools to begin with: `ask` raises a thread, one question with its
  background, what it blocks, its own replies and its own state; `choose` offers choices, a
  fork with a closed list of options, what each leads to and costs to undo, the one the
  agent elevates and why, any stake it has, and whether work goes on meanwhile. These are
  the two exchanges of section 14, given a form.
- An answer to choices that is none of the options turns them into a thread. A widget whose
  tool the page does not know is shown as its name and arguments, with no controls.
- A table from tool name to component is the only place a widget is chosen, so another
  widget is a component and a row.
- Something with an open widget waits on the human, and carries that sign on every skin.
- Changed 2026-12-16: the conversation no longer reads bottom-up. In the bar's chat the box is
  at the top of the bar's panel; open items are first, above the messages, newest first, then
  the rest, newest first. An item answered or ended goes back to its place in time order.
  The person found a pending item at the very bottom easy to miss.
- The column holds a button for each open widget that points the bar at its speaker.
- The page is built against the made-up world. The tools are built for the author of a
  `plan` task only (2026-12-01, `SAL-PL-5-ideation-and-suggestions.md` P2): each call is a
  `questionAsked` or `choicesOffered` event in the task's log, numbered by its place there.
  A step that ends with one open that blocks neither passes nor fails, and the task waits
  on the person (P3). Each is a widget in the task's conversation in the bar, and the person
  replies, takes an option, follows up or withdraws there or with `salon answer`, each a
  `questionReplied` or `questionWithdrawn` event; once none that blocks is open the step
  runs again (P4), from its draft, told each question it put with what the person said,
  who said it and when, and to write the answers into the plan's "Decided". A step asks in
  at most two rounds, an attempt that asks being one, or as many as its `limit` says;
  after that `ask` and `choose` are refused and it is told to put what is undecided under
  "Open" (P5).
  A reply or withdrawal made while a process holds the task is not refused for that. It
  is kept at once in the task's folder (`replies.jsonl`, only added to), and what would
  be refused is refused counting what is kept. Only the holder of the task's lock writes
  the log: it records what is kept while it runs, before it opens or approves a gate or
  finishes, and before it lets the task go; where it is gone, the next holder records it
  first. A move that is refused, or drives nothing, records what it finds kept and lets
  the task go without driving it on, so that its refusal is heard at once; a task so left
  waiting on no answer stands stalled until resumed. The attempt under way is not
  changed: a reply recorded while it ran does not count as seen by it, so a step asking
  still runs again.
- `plan` is a built-in workflow (P6). Its planner, on the strong model, writes
  `docs/salon/plans/**` and `docs/salon/concepts/**` and not `design.md` (in a task of an
  approved plan, that plan's territory: section 2, point 10), and its standing
  text (`Texts/plan.md`) says what a plan is here and that it may change as much of the
  behaviour as the request needs. A check step runs `plans`, salon's own check, which a
  repository may not define: what `salon plan check` says of the plans in the worktree,
  counting only the plan the task writes, which is refused besides where it has no
  document or names no territory. A refused plan goes back to the planner with what was
  refused. The reviewer (`Texts/review-plan.md`) is given every question with what the
  person said, and holds the plan to the code where it says what the code does now, to
  steps that can be checked, and to each answer being under "Decided"; not to the code or
  the design where it proposes to change them. The planner asks what is the person's to
  decide (a setting, command or file added, behaviour taken away, how far the work
  reaches, what tokens buy, words to approve) and does not leave it to the approval; "Decided" holds only what the person
  or the request said, the author's own choices apart, and the reviewer fails an author's
  choice under "Decided" and a choice of the person's not put to them (P10). Then the gate. Its two steps are named
  only by it: an assembled workflow may not.
  Changed 2026-12-14, SAL-PL-30: a plan holds a choice of its own (section 2, point 16) only
  where work must come before the answer, and every other question is asked while planning.
  Every step whose work depends on a choice waits on it. A gate's line sends the person nowhere
  else to read or to tick: what is to be read is a `Read:` line, a decision is a choice line,
  and steps of other plans that the plan does are a choice of ticks (SAL-CN-7, SAL-CN-10).
  The planner and the owner are told so (`Texts/plan.md`, `owner.md`,
  `owner-tool-propose-change.md`), and the owner that a brief gives no answer of a choice the
  step does not wait on (`owner-tool-brief.md`).
- Changed 2026-12-05, SAL-TK-211: a plan keeps the documents that describe what it changes.
  Where a plan changes described behaviour, its territory names the describing documents,
  such as this one, and each step that changes the behaviour says that it updates them. The
  planning task does not update them itself. The human chose this on 2026-12-04, of the
  points SAL-PL-18 put to them: "I think the planners choices here are reasonable". The
  text then changes with the behaviour, is reviewed with it, and no later step has to find
  out what changed. Steps that update the same document come one after another, as for any
  file. The planner is told so, and the reviewer fails a plan whose territory leaves such a
  document out, or with a step not ticked that does not say it updates it. Neither
  `salon plan check` nor an approval asks it, since which documents describe a change is a
  judgement, and a plan already approved is not held to it.
  Changed 2026-12-14, SAL-PL-30: the reviewer also judges what code cannot of a plan's gates
  and choices. It fails a gate's line that sends the person elsewhere, a step that another
  answer would build differently and that does not wait on the choice, a choice marked
  `unawaited` that a step depends on, and a choice the person could have answered while the
  plan was written. What the plan's check refuses, it is not told to look for.
- A Desk that has the `plan` workflow is told (`Texts/plan-first.md`, P7) to propose a
  `plan` task first for work that touches many files or more than one concept or is not
  yet decided, and to say why; to plan where the user asks and not where they say no plan
  is needed; and to ask only what shapes the task, leaving the rest to the planner. It does
  not tell the user how few questions there will be, nor leave a decision to the approval
  (P10).
- A plan with an address in the checkout that was never approved is on the page (P8),
  waiting on the user, with its steps, its territory and budget, and what approving it
  would be refused for. Approve does what `salon plan approve` does, with a budget asked
  for where the document names none, and is disabled while anything is refused. What the
  page does not look for, such as uncommitted changes to the checkout's copy of a plan
  it needs that is not approved, or a branch of the plan's name already there, the
  approval refuses with its own message. The other plans are read as section 2, point 11,
  says.
- Section 9 gives boards a tool called `ask`, by which an agent asks other agents and
  waits, and it is not built. This one asks the human and keeps the name; the boards'
  is to be renamed when it is built.

Changed 2026-12-15, in SAL-PL-32: **what an agent says to the person is drawn from a form.**
The person, 2026-12-14: "agents can underestimate the mental cost of a human reading large
paragraphs of text, or even just a sentence, compared to a structured UX object". So far this
is drawn for the reviews and the authors' steps, and for a task by its last author's. `AgentReport.razor` draws a verdict with an icon and a colour, the
figures, a row for each finding with its detail closed, and the whole result one click away.
`AttemptReport.razor` chooses the verdict, for a step and for a task alike.

- The findings are the attempt's own, from `ReportSent`: each attempt keeps its last report,
  and what was sent before an attempt was cut off and begun again does not count.
- The figures are salon's: the latest test run the attempt made, its time, the files it
  changed and its tokens. An agent never gives them.
- A step with no report shows the verdict, the figures and the first line of its result. An
  author's verdict is then salon's, passed or failed. Nothing is read out of old texts.
- An author's verdict is its own: done, partly done or needs you. A step that fails shows
  failed, whatever it said, except that needs you is shown as said.
- An attempt whose agent gave no answer, or that salon failed on other grounds, shows "No
  verdict", not a fail.

Changed 2026-12-16, in SAL-PL-40a: **a Desk's column shows what needs attention before what
has happened.** After what waits on the person come the active plans, by title and state, and
only then the notes and the commit history, both folded with a count of what is loaded. A plan
listed as waiting is not listed again among the active ones, so that no request is hidden and
no plan is shown twice. A failure to read the notes is never folded away.

Changed 2026-12-16, in SAL-PL-40b: **one short title is used for navigation, and the complete
scope stays in the document.** A plan may give it on a `Display title:` line beside its
territory. The heading is not rewritten: the plan's details show it, and the summary commit
keeps it. The planner adds the line where the heading lists several features, and the reviewer
checks it; code cannot tell such a heading.

Changed 2026-12-16, in SAL-PL-40c: **a plan's state and next step are drawn from values, not as
a sentence.** State, check, elapsed time and next steps are separate fields. A routine cause,
such as a branch having moved, is in a hint; a failure, blocked work or a required decision is
never only there. The page does not read the sentence to find these: `PlanDoing` carries them,
and builds the command line's sentence from them.

Changed 2026-12-16, in SAL-PL-40d: **titles name changes, states describe current work, and
explanations open on request.** The person, 2026-12-16: "We especially want to avoid "agent
writing", a distinctive style of UX that agentic development can produce that sounds unhuman,
overcomplicated, and difficult to parse." The bar's prompt follows it: "Message…", with `/`
shown apart as a key. SAL-PL-39 before and after:

- *Before.* The column's heading was "SAL-PL-39 Left bar and inspector: resource popup,
  transcript view, files tree, role titles, commit history", with SAL-PL-39 drawn again
  beside it.
- *After.* The heading is "Left bar and inspector: resource popup, transcript view, files
  tree, role titles, commit history", with SAL-PL-39 once beside it, and its state in a field
  of its own. Its document has no `Display title:` line, so the page's title is still the
  whole heading: the rule is not yet met for this plan.

Changed 2026-12-16, in SAL-PL-40f: **a task's facts are one line below the toolbar, and
opening at full width is an icon in it.** The person, of the inspector: "This should be
prominent, towards the top, and should expand/collapse between a 1-line summary and an
expanded details", and "We dedicate entire rows of layout to things like "Open at full
width", which should be an icon button in our toolbar." The line shows actual values,
workflow, branch and start time, not a label such as "Details". Decisions and errors are
not folded into it. A plan step with one task no longer stands above the task's title: its
state and brief are in the breadcrumbs.

Changed 2026-12-16, in SAL-PL-40g: **a plan's move is answered in parts, below the toolbar.**
The person: "We show a large, green, unstructured message when we select a plan that talks
about a bunch of stuff. This should be structured, and below the toolbar." The move gives the
page a verdict, facts, warnings and folded details beside its message, which stays as it was
for the command line and older readers. The page never reads the message for them. Warnings
and what to do next are not folded, and an approval that waits for its merge is not called a
landing.

Changed 2026-12-16, in SAL-PL-41a: **the work area has the most room on a desktop.** At 1280
pixels wide, with the column not widened, a skin has at least half the window: about 15% goes
to the left bar, 53% to the skin and 32% to the column. The bar and the column follow the
window's width between a smallest and a largest size. What it costs: names in the left bar
and in a narrow list wrap onto more lines, and are not cut off; the column is narrower than
before; at 641 pixels, and while the column is widened, the skin has less than half. Widen and
folding the bar away stay the ways to trade room. Up to 640 pixels the layout is as it was
(but see SAL-PL-43a below).

Changed 2026-12-17, SAL-PL-43c: **at 640 pixels and below, the header, the outline's rows and the
Usage tables fit the width, and the page never scrolls sideways.** With the machine shown, the
header has two columns: the name and build take what is left, and the machine sits beside them
rather than over them. An outline row keeps its twist, its kind and its title on one line, and
only the id and the Open link may wrap beneath. Usage's tables are stacked as before. Just
above 640 pixels a Usage panel scrolls its table sideways inside itself, since the table's
columns can be wider than the panel there. A field for an amount in a toolbar takes what its
row leaves, so its button and Cancel stay beside it. Friction's table is not stacked: its test
names stay readable in the width that is left.

Changed 2026-12-17, SAL-PL-43b: **at 640 pixels and below, the column is full-width detail
with a Back.** The skin has the whole width until something is selected, and the Desk the
column shows by default is not drawn over it. A selection, also one from a `?at=` link,
makes the column the whole page, with Back above it. The skin is hidden beneath, not removed,
so it keeps its size, scroll and the plane's view; the plane does not move to a selection
made while it is covered. Choices made:
- *History.* A selection the person makes on a narrow window adds a history entry, marked
  with the entry state `salon-detail`, so the browser's Back returns to the previous
  selection or to the skin. A change the world makes, a link followed to this page and the
  first write of the address replace the entry as before. Above 640 pixels every write still
  replaces the entry, so Back leaves the page.
- *Back.* Where the entry is marked, Back goes back in history. Where it is not (a direct
  link, or a link from the bar), it clears the selection in place, so there is always a way
  to the skin and the page is not left.
- *Chat and dialogs.* With a chat or a dialog open, a step through history closes that and
  is refused (`NavigationLock`, asked of `detail.js`), so the selection stays. The Back button
  does the same. The sidebar drawer already shuts on any step.
- *Place.* `detail.js` keeps each selection's focus and detail scroll, and puts them back on
  the way back. A selection opened afresh starts at the top with focus on Back, unless the
  focus is in the bar.
- *Known limits.* A window made wider after selecting on a narrow one keeps those entries, so
  Back steps through them. A task's note being typed is lost when the selection changes, as
  it is above 640 pixels. On a phone a plan's inside is not drawn on the plane, since selecting
  it opens detail; its steps are reached from the column.

Changed 2026-12-17, SAL-PL-43a: **at 640 pixels and below, navigation is a drawer.** The
stacked sidebar filled the upper half of a phone's screen.

- The drawer is the same sidebar, opened by a Menu button in the header that carries the number
  waiting on the person. It is always labelled: collapsing is a desktop preference and is kept.
- One thing lies over the page at a time: the drawer, the bar's panel, the machine panel, the
  Add repository dialog or the View switch.
- Who a message goes to is readable before it is sent: it has its own line in the closed bar,
  and no name in the open panel is cut.

A change of size refits the plane's view while it is the one the page chose. After the person
has panned or zoomed, the zoom and the point in the middle are kept instead.

Changed 2026-12-17, in SAL-PL-41c: **current work comes first in the list.** A Desk's plans
are grouped: those that need attention, then active work, then history, which is folded with a
count. The list opened on the earliest finished plans. A label shared by a group is said in
its heading alone. The plane's order and movement are unchanged.

Changed 2026-12-16, in SAL-PL-41b: **names on the plane are sized and placed for the zoom.** A name is never smaller than 12 pixels on the screen. Names are given room in this order: the selected thing, what waits on you, what runs or is checked, the Desk, other unfinished work, finished work. A name goes under its mark, else over it, else is cut short the same two ways, else is left out; it never lies on a mark, another name or a control. Far out, finished work has no names. A mark's tip, on hover or keyboard focus, gives the whole name. Only names follow the zoom: which marks, links and detail are drawn still follows the state and the selection.

Changed 2026-12-17, in SAL-PL-41d: **entering the list shows the selection, once.** The way to
the selected row is opened when it is selected, not on each draw, and its row is scrolled into
view on entry, or when it first arrives. Holding the way open for as long as a thing was
selected undid the reader's folding, so the list keeps what the reader closed about the
selection until it is selected anew; a plan that finishes under the keyboard leaves folded
history folded. No change of the feed scrolls the list. The plane moves as before: what is
closed in the list is not closed there, and only the list puts the keyboard on a folded
heading in place of what is under it.

Changed 2026-12-17, SAL-TK-504: **usage reads from the current limit period to the past.**
The page shows the current period first, then the range selector, the figures it filters (by
model, by repository, by day) and last "Passed on rerun", marked "All time" so that it does
not read as filtered. Each period carries the offset from UTC in force at its ends, since a
zone's id or standard name ("GMT Standard Time") misleads under daylight saving. The zone is
named by its id as the machine gives it: the build runs with invariant globalization, so
salon does not turn a Windows id into an IANA one. On a narrow screen the two widest tables
stack their rows rather than scroll sideways.

Changed 2026-12-17, SAL-PL-42b: **a test that passed on rerun is easy to read, and has one
name on Usage and Friction.** Both pages say "Passed on rerun", and one component draws the
test (`TestName`).

- The method leads, in words. The class follows with its namespace, since two classes may
  share both a method and a short name. Parameters stay as written: they can hold any mark
  a name is split on.
- A name that is not plainly a namespace or class, a method and at most one bracketed group
  is shown as it is. A wrong reading would be worse than a long one.
- The exact name is in a read-only field behind "Full name". The browser selects and copies
  from it by keyboard, pointer or long press, so the page needs no clipboard script.
- The words are for reading only. Rows are keyed and grouped on the exact name.
- The count is headed "Reruns" on both pages. What each page counts is as before.

## 4. Triage

Triage decides two separate things: the **shape** of the workflow, and the **model** on each
step.

Illustrative shapes:

| Tier | Shape | For |
|---|---|---|
| 0 | One executor, driver runs existing checks, orchestrator confirms the change was side-effect free | Edits that cannot change behaviour: a typo in a translation string, prose in documentation |
| 1 | One executor, then independent review by a different model | Small contained changes |
| 2 | Plan, implement, spec-derived tests, review | Features, anything with unclear requirements |
| 3 | Several tier-2 tasks against one plan document, with a review across them | Long multi-part work |

### Unverified work

**Decided 2026-11-24:** a linear workflow may end without a verifier, but only for a task that
has no chance of introducing bad behaviour. "Fix this typo in a translation string" is the
model case. Renames, configuration and other "mechanical" edits do not qualify: they can
change behaviour, so they start at tier 1.

**Decided 2026-11-25: the orchestrating agent makes the call, and confirms it afterwards.**
In keeping with flexibility of thought, this is judged per task, not fixed per path:

1. Before the task, the orchestrating agent judges that the task is side-effect free and
   chooses the light workflow.
2. The executing agent does the work and returns a short account of what it changed.
3. The orchestrating agent reads that account and confirms the change was in fact
   side-effect free. If it cannot confirm, the task is promoted to a reviewed workflow.

A list of side-effect-free paths can inform that judgement, but it is a per-project choice,
not a rule of the engine. A project that wants one writes it down (in its `CLAUDE.md`, a role
prompt, or `salon.json`) and the orchestrating agent weighs it with everything else. The
validator does not read it.

How this sits with the rest of the design:

- **Invariant 1 is kept, not excepted.** The confirmation in step 3 is a verification the
  author did not produce. What tier 0 drops is the full review, not the second pair of eyes.
  In workflow terms the confirmation is a `Verify` step with a narrow question.
- **The confirmer reads the diff as well as the account.** The account is the author's claim;
  the diff is the evidence. For a task this small the diff costs almost nothing to read.
  (Agent's addition to the ruling, open to objection.)
- **The driver's checks still run.** A translation edit can break a format placeholder, and
  the build or tests are what catch it.
- **The model-selection rule still holds.** The orchestrating agent judging a *task* as
  side-effect free is a judgement about the work, not about its own ability, so it does not
  conflict with "graded, not self-assessed". The executing agent's opinion that its own
  change was harmless is not what decides; the orchestrating agent's reading is.
- **Promotion on evidence** stays as a backstop: a diff larger than a tier-0 limit promotes
  the task whatever anyone judged.

### Where a task runs

**Raised by the human 2026-11-25.** Triage decides a third thing besides shape and model:
where the work happens. The orchestrator dispatches some tasks to a worktree and runs others
in the main tree. The deciding factor is mostly lifetime:

- **Worktree:** anything long-running, and anything that would conflict with other tasks
  running in the main tree.
- **Main tree:** short tasks that will be finished before anything else needs those files.

The engine today runs every step in a worktree, and several guarantees lean on that: a failed
or out-of-scope step is discarded by deleting its worktree, and the task branch keeps the
user's branch untouched. **Open:** how those hold in the main tree, where the user's own
uncommitted changes sit beside the agent's, and whether the driver commits there or leaves
the change for the human. Not designed yet; it needs its own plan.

Rules proposed for triage:

- **Shed planning before verification.** Tier 1 drops the plan and the clarifier but keeps an
  independent check **[research]**.
- **Deterministic floors.** Path rules (auth, migrations, payment, CI config) and size rules set
  a minimum tier the designer cannot go below. The model may argue up, never down
  **[research]** supports gating by rules, not judgement.
- **Promote on evidence.** If a tier-0 diff exceeds its declared size or touches files outside
  its declared scope, the driver promotes the task to the next tier. Starting low is then cheap.
- **Record the call.** Each triage decision and its outcome goes in the log, so the rules can
  be tuned from real misjudgements.
- **Spend strong models on planning and review.** In one reported task, planning and QA were
  under 10% of total spend **[research]**, so a strong model there costs little. Mechanical
  implementation and exploration can go to cheaper models. The model profiles
  below say which models those are.

### Model selection is graded, not self-assessed

Decided 2026-11-24: which model does a piece of work is chosen from objective results, never
from a model's opinion of its own suitability. Models are poor judges of what they can do.
This matches the finding that a model left to calibrate its own effort skipped mandatory steps
**[research]**.

The rule has two halves:

- **No self-assessment as input.** Salon never asks a model whether it can handle a task, and
  no confidence a model reports about its own future work affects selection.
- **The asymmetry.** A model saying it is stuck or blocked is still honoured, as a failure
  signal. A model may report that it failed; it may not vouch that it will succeed.

### Model profiles

Decided 2026-11-24: the grade is a **profile of each model, built from research done online
and embedded in the provider's adapter.** The aim is a sound general opinion of what a model
is good at and where it is weak, not a measured score per task.

What a profile holds, per model the adapter offers:

- **strengths and weak areas**, as tags from a fixed vocabulary salon defines (for example:
  planning, large refactors, mechanical edits, code review, test writing, UI work, long
  context, following strict instructions), each with a one-line note
- **cost and speed tier**
- **known failure habits** worth designing around (for example a tendency to edit tests to
  make them pass)
- **sources and the date reviewed**

How it is used:

- The adapter exposes its profiles through the provider contract. The engine and the designer
  read them; they never ask the model.
- Triage matches the task's observable features (kind of change, areas touched, size of scope)
  to profile tags, then takes the cheapest model with no weak area in play.
- The verifier is chosen the same way, with one more test: its weak areas should not be the
  same as the author's.
- **Promote on objective failure** still applies in-task: if driver-run checks fail, the next
  attempt goes to a stronger model.
- Role levels ("cheap", "strong", "verifier") in `salon.json` remain as the project's
  override on top of the profiles.

How a profile is made:

- Research across independent evaluations, benchmark results, vendor documentation and
  practitioner reports, weighted in that order. Vendor claims alone do not establish a
  strength.
- Written up with citations, reviewed by the human, and committed with the adapter as a data
  file. Agents cannot change it at run time.
- **A living document.** The landscape moves fast, so a profile is expected to be edited often:
  when a provider releases or retires a model, when new evaluations appear, and when task
  summaries show the profile was wrong. Each change is dated, and an entry not reviewed within
  a set age is marked stale.

Limits:

- **It is a general opinion.** Public results may not carry over to a particular codebase or
  language. Profiles stay coarse on purpose.
- **A model researching its own profile is close to self-assessment.** Reading published
  evidence is not introspection, but the citations and the human review are what keep it
  honest. Where possible the research is done by a different model from the one profiled.
- **Profiles age quickly.** A dated profile for a superseded model is worse than none.

Not adopted: calibration suites replayed from project history, and a scorecard computed from
task history. Both were considered and set aside as more machinery than the goal needs. Task
summaries still record model and outcome per step, so a profile that proves wrong in practice
can be corrected by hand.

The cost case for doing this at all: multi-agent pipelines were reported at 10 to 15 times
overhead on trivial tasks **[research]**.

## 5. Provider independence

### Adapter contract

An adapter runs one agent step and returns a normalised event stream.

- Input: the step's prompt as salon built it, working directory, model, budget, output schema,
  requested tool policy.
- Output: stream of normalised events (text, tool call, file change, usage, finished), and a
  final structured result.
- Capability flags: can restrict tools, can enforce write scope natively, supports structured
  output, supports resume, has a sandbox.

**No answer.** A failed ending may say that the agent gave no answer, so that its failure says
nothing of its work. The adapter sets this flag for a missing or malformed verdict, a process
that broke or was stopped, a session that ended with no result and the provider's usage limit.
A verdict of fail that was given is an answer. Success is never set with the flag. A step's
finish in the task log records it, as it does for a provider that threw or ended without a
finished event, and for a provider's step stopped by the person while it ran. A log from before
reads as unset. The engine counts such a step as failed all the same. A step ended by the usage
limit is not finished, so it records nothing there.

**The error stream is no result.** What a provider's process writes to its error stream may be a
harmless warning, so it is no part of what a step said. A step that salon stopped at its time
takes nothing from it, and neither does a step whose provider gave a result of its own, an error
result or a non-zero exit with a result included. Only where the process ended with no result and
salon did not stop it does the failure carry the end of the error stream, named as the
provider's error stream, since nothing else says why. The provider's usage limit is still found
when only the error stream says it.

**Source control is apart in the same way.** `Salon.Core` and `Salon.Engine` reference nothing
specific to any source control. The engine reaches it only through
`Salon.SourceControl.Abstractions`, is given it by the program that runs it, and has no default.
Nor do the two start a process but through the command runner, with two exceptions in the
engine: the page's server, which serves while the page is looked at, and the browser, which
salon talks to while it runs.

**What a class needs is required.** No constructor or method falls back where the caller leaves
out a clock, a command runner, a provider, source control, a queue, a data folder or a spending
limit, so leaving one out does not compile. A caller that wants no queue or no data folder writes
null. Only the registrations make one of these or read `TimeProvider.System`,
`DateTimeOffset.Now` or `DateTimeOffset.UtcNow`; waits on files in real time read `DateTime`. No
class or component takes `IServiceProvider`: it takes what it needs by name. A test reads the
source for the making, those three reads and `IServiceProvider`, and names each file it excepts
and why.

Two families of adapter:

- **Agent harnesses** (Claude Code, Codex CLI, Gemini CLI and others), driven headless as
  subprocesses.
- **Raw model APIs**, with no tools. Enough for classification, triage and review over supplied
  text.

### The provider's usage limit

A provider that refuses to go on because its usage limit is reached has found nothing wrong
with the work. The adapter recognises that ending and says so on the finished event, with the
reset time where it can be read; core holds no text of any provider. The Claude Code adapter
takes only the harness's own line, whole, from a session that failed: an agent that mentions a
limit has not hit one. A reset given as a time of day is read as the next such local time.

- **A step** so ended is not finished. The task stops, not escalated, and no loop count or
  time-out is counted. `salon resume` runs the same attempt again from its base: what the agent
  had written is dropped, and what it asked stays. An agent that had already said the work
  cannot be done is taken at its word. The server resumes the task once the reset of its latest
  stop has passed, whether or not the task is of a plan: the work was already approved, and
  waiting costs nothing. It has `salon resume` run, as the person would, and starts nothing
  itself. A resume it asked for is not asked for again for 5 minutes. A reset already past when
  the stop is recorded is waited on for 5 minutes too. Where no reset is known, or no server
  runs, the task waits for the person, who may also resume it before the reset.
- **A turn** of an owner or a Desk so ended neither answers nor fails what it was told: that
  stays pending and still the agent's. No turn is given before the reset. Where no reset is
  known, none is given for 15 minutes unless the person says something. A turn asked for in
  that time records nothing.

### Initial agent state

**Decided 2026-11-25:** salon manages an agent's starting state as far as it can. Context is
passed in explicitly, not left for the harness to discover.

- An agent starts clean: none of the machine's or the repository's harness settings,
  personal instructions, plugins, hooks or tool servers, unless salon put them there.
- What the agent should know, salon tells it, in the step's prompt: project instructions, the
  description, the scope, earlier results. The engine assembles the prompt, so it is the same for
  every provider. The task's folder does not keep it.
- The benefits are that a task behaves the same on any machine, and a difference between two
  tasks can be put down to the model or the description and not to hidden context.
- Each adapter is responsible for switching off its harness's own discovery as far as the
  harness allows, and for saying where it cannot.

**Texts.** Salon's texts are the Markdown templates of `src/Salon.Core/Texts/`, built into the
assembly and filled through `Texts.cs`, a value being written `{{name}}`. Some shorter passages
are still written in code, among them most roles of the step library and the headings and lines
of a prompt that follow from the task's state.

**A step's prompt.** `src/Salon.Core/PromptBuilder.cs` builds it for each attempt, in this
order, each part only where it applies:

1. the goal, the step's place, its workflow and how it works (`Texts/step.md`);
2. the step's role;
3. the repository's context files;
4. the task's description, and for the author of a plan, the plan's address;
5. the notes on why the step runs again, and those the task was retried with;
6. for an author: where it may write, what salon put back, a conflict with the plan's branch,
   why the last attempt was sent back or stopped, on a second attempt or later the result of
   its last attempt that gave an account, and the person's answers;
7. for a reviewer: where it and the author could write, the file that holds the change, on a
   second review or later the file that holds the change since the last one, what salon put
   back, a conflict, the plan being built, the check results, what was looked at, the questions
   asked, every earlier review its step gave, oldest first and marked as passed or failed, with
   how to go about the next one, and the verdict wanted;
8. the time the step has, and what to know of the tools it holds;
9. the results of the steps it takes as input, and for a reviewer those of the steps it
   verifies, each result once.

**A repository's files** reach a step's prompt only by `contextFiles` in `salon.json`. It is
empty unless a repository sets it, and this repository sets it to `AGENTS.md`, so a step is not
told what `CLAUDE.md` says. Each file is read as committed on the task's branch, and one that is
not there is left out. Apart from these, a repository's own workflow gives its steps' roles and
`salon.json` the checks' commands, and an agent may read its working copy with its tools.

### Session compression

A long session outgrows its context window, and every harness has some way of compressing it:
Claude Code's `/compact` and its automatic equivalent, similar features elsewhere. Salon
treats this as a named concept in the adapter contract, not as something that happens
invisibly inside a provider, for two reasons:

- **It loses detail.** An agent that has compressed its session may no longer hold the exact
  wording of the description or of an earlier finding. That is worth knowing when reading its
  result, so every compression is an event in the task log and a count in the task summary.
- **Salon needs to control when it happens.** A step can set the size at which its session is
  compressed. Later, long-lived sessions (the user-facing agent, a swarm member) will need
  compression on demand at a boundary salon chooses, such as between plan steps.

The contract carries: a capability flag for "can compress a session", an optional threshold
on each step request, a normalised "session compressed" event, and, for sessions that outlive
one step, a request to compress now. An adapter without the capability ignores the threshold,
and the driver then knows a step on that provider is limited to one context window.

Compression does not replace the plan document. The plan is still what survives; a
compressed session is told to re-read it.

As of 2026-11-29 that is built for conversations: the Desk's session is given its standing
text again at the turn after it was compressed (`desk_and_dogfooding_plan.md`, G). A task's
step is not told. A `SessionCompressed` event is recorded, and the step's next prompt
carries nothing new, since a step has no next prompt. Proposed, the author's, open to the
human: the first `build`, `test` or `report` result after a compression ends with a line
telling the agent to read its brief and plan again. OpenHands never compresses a session's
first events, so its first user message survives every compression. Whether Claude Code's
compression keeps salon's brief, which is the step's first message, word for word is to be
tried first. (`research_notes/Multi agent coding orchestrator lessons/openhands.md`.)

### Tools salon gives agents

**Decided 2026-11-25.** Agents do not get a shell in order to build and test. Salon offers
`build` and `test` as tools an agent can call, served over MCP, and salon carries them out.

- **Salon interprets the call.** The agent says what it wants (`test`, optionally with a
  selection of tests); salon maps that to the project's configured command, runs it in the
  step's working directory, and returns the result. The agent never composes a command line.
- **Parameters are salon's, not the build tool's.** Test selection is a named parameter that
  salon validates and translates. A project on another build system configures a different
  translation and the agent's call does not change.
- **A selection stays inside the project's filter.** `tools.test.within` in `salon.json` is a
  filter that holds `{selection}` once, and otherwise only the characters `each` and `join`
  may hold. Salon puts the joined selection inside it, then quotes the whole, so a selected
  name cannot run a test the filter leaves out. Where `join` is an "or", the project writes
  parentheses around `{selection}`, or every name after the first escapes the filter. The
  `test` tool's `everyTier` leaves `within` out, and is refused without `select`, since the
  whole command keeps its own filter. The answer to a filtered selection says that the
  filter applied, so a test that did not run is not taken as passed. The rerun of a check's
  failed tests always leaves `within` out. Without `within`, a selection is not filtered.
- **Every call is an event** in the task log, with its result, so the GUI can show an agent
  building and testing as it works.
- **These calls inform the agent; they do not judge it.** The driver's own Check step still
  runs afterwards and is the only result that counts (invariant 4).
- **No check is run when the agent edits.** SWE-agent's linter, which rejected an edit that
  broke the syntax, was worth about three points in 2024 on an editor that worked by line
  ranges. Once its default editor became exact-string replacement, as Claude Code's is, its
  authors made the linter optional and advisory. Not to be proposed again without new
  evidence. (`research_notes/Multi agent coding orchestrator lessons/swe_agent.md`.)
- **Built 2026-11-28** (`plans/command_reports_plan.md`): **what a check or a call said is
  read into a report.** A named reader (`dotnet-test`, `dotnet-build`; `CommandReaders`)
  turns a command's output into a `CommandReport`: projects and failed tests, or errors and
  warnings, or why a run broke off. In `salon.json` a check is its command line, or
  `{ "run": ..., "reads": <reader> }`. A report is derived from the output each time and
  never recorded; the events keep the whole output. The author sent back to is given the
  report of the check that failed, and the tail of the log where there is none. A failed
  check's step result, the task summary and the Desk's line say what failed. An agent's
  `build` or `test` call returns the report; a third tool, `report`, gives one failed
  test's whole message, trace and output, or the tail of the log. The page shows a check or
  a call as a line with its failures, and the log behind a disclosure. A check recorded as
  slower than usual also has a line with the time it took and the usual time, seen while
  the check is closed. Not built: a check whose run broke off is not run again.
- **Built 2026-12-01** (`plans/done/look_plan.md`): **`look` takes pictures of the project's
  page.** A project that has a page says in `tools.look` of `salon.json` what command
  serves it. Salon starts that command in the step's worktree on a free port, has a
  headless browser of the machine's load each path the agent gives, writes a picture of
  each into the step's scratch directory, and stops both. It is offered as `build` is, to
  authors and verifiers alike, and is held to the same rules. The agent reads a picture's
  file to see it.
- **Built 2026-12-04** (`plans/SAL-PL-16-scripts-tested-by-running.md`): **`look` takes
  steps, and the page's scripts are tested by running them.** A call to `look` may give
  steps, done on each path in order before and between pictures: click, hover, type,
  press, wheel, drag, wait and picture. A step names its target by its spoken name, with
  its role where wanted, or by a CSS selector, never by position. The scripts of the page
  are tested in the `process` tier by loading them in the machine's headless Edge or
  Chrome, the browser `look` uses; a test fails where the page throws or writes an error
  to its console, and where the machine has no such browser.
- **Built 2026-12-02** (`plans/done/plan_step_tool_plan.md`): **`plan_step` ticks and splits a
  task's own plan steps.** It is offered to an author whose task names steps of a plan.
  Salon writes the change into the plan's document in the step's worktree, refuses any
  other change to it, and the reviewer holds it to the code.
- **Built 2026-12-02** (`plans/done/resource_queue_plan.md`): **a call may wait before it
  begins.** A `build`, `test` or `look`, and each check, claims memory and processors from
  the machine first, and waits in one line with every salon command on the machine. A check or
  tool may declare `claims` in `salon.json` in place of the measured estimate. A call that
  waits long is answered with its place, and keeps it. Section 11, "Sharing the machine", has
  the rest.
- **Provider-neutral.** Any harness that speaks MCP gets the same tools. Boards, the Desk and
  spawn requests can be reached through the same server later.
- **`ask` and `choose`,** by which the author of a `plan` task raises a thread or offers
  choices to the human (section 3). Like `build` and `test`, each call is an event. The
  human's answer is an event too, and reaches the agent when the step runs again.

**The cost, acknowledged:** this makes salon weaker at fixing the build and test setup
itself. An agent repairing a broken test runner, a package restore or a build script needs to
run things salon did not anticipate. For that there is a **shell right**: a specific right of
a step, off by default, granted in the workflow when the task calls for it, in the same way
as the spawn grant in section 10. A step holding it is marked as such in the task summary.

Without an OS sandbox a shell right is the user's full rights (see the limit noted under
"Enforcement belongs to salon" below), which is the reason it is a right and not a default.

**Rights, built 2026-11-30** (`plans/done/rights_plan.md`). A right is a named ability of a step
beyond reading and writing its own worktree. Salon defines each in code (`Rights.cs`);
the repository offers some in the `rights` section of `salon.json`; a step is granted
them, per step and only an author, in the workflow; approving the proposal is the grant.
The preview marks each right on each step, and says in a banner when a step can read the
whole web. The driver records `RightsGranted` when the step starts, and the task summary
has a "Rights granted" section. A grant may narrow what `salon.json` offers, never widen it.
The right `write` gives the tool `delete`, which removes files from the worktree. Salon
checks every path before it deletes any: each must be a file, reached through no link, not
ignored by git, and inside where the step may write and not protected. One that fails
refuses the whole call.
The first is `web-read`, which gives the `fetch` tool. It reads one URL, no query string,
from the step's hosts, a list or `any`; `any` is refused unless `salon.json` sets it. It
refuses local, private, link-local and metadata addresses, checks each redirect again,
caps size, time and count, and returns the text marked as untrusted. Each fetch is a tool
call in the log, and a step without the right is refused. `search`, a query sent to one
named provider, is planned and not built. Spawning (section 10) is to be a right too.

**Reading a cited log, built 2026-12-15** (plan `SAL-PL-31`). An author or a reviewer whose
task's description cites a task or a plan is given `read_log`. No right in a workflow or in
`salon.json` grants it: the citation does. A citation is the address of a task or of a plan,
a step's address citing its plan, or a task's id, each written as a whole word. Its bounds:

- **Which logs.** Only the log of a task or of a plan run that the description cites, read
  from the main checkout of the step's own repository. It takes an address or a task's id and
  no path, and reads nothing through a linked file or folder.
- **Which events.** Step starts and ends with their results (a result is the last words of the
  step's agent), tool calls by name with how long each took, waits in the machine's queue,
  check results with their output, and escalation reasons. Of a plan run: its tasks starting
  and ending, the checks of its branch, and what stopped it. No conversation text, nothing of
  the provider's raw stream and no other tool's output is given. The kinds of event let
  through are named in the code, so that a new kind is left out until it is named.
- **How much.** At most 20,000 characters a call. The agent asks for the next part, or for
  one step only. The answer is marked as data and not instructions.

An agent can read a secret which a check printed, and the secret can then reach the model's
provider. Salon does not try to find secrets in free text; the tool tells the agent to copy
none into a committed file.

#### Scripts

**Decided 2026-11-25.** Between the fixed tools and a shell sits a third tool, `script`,
which runs a named, registered script: a mass rename, a clean-up of temporary files, and
tasks of that nature.

- **A script must be submitted to the Catalogue and approved before anything can run it**
  (section 16). An agent that needs one writes it and submits it; it does not run its own
  unapproved code.
- **Approved scripts are kept and reused.** The register grows into a project's own toolbox,
  and a later agent calls an existing script by name with parameters.
- Each call is an event in the task log, like `build` and `test`.

Open: what language scripts are written in; what the Catalogue checks before approving, and
whether a human signs off on new ones; whether an approved script is pinned by content so an
edit needs fresh approval (proposed: yes); and where the register lives (proposed:
`docs/salon/scripts/`, committed, and outside every agent's write scope like the rest of
salon's configuration). A script is arbitrary code with the user's rights, so approval is a
security decision, and the submitter's own model should not be the one to approve it.

#### Where a verifier experiments

**Decided 2026-11-25.** A verifier may add new probe tests, and only in a defined probe
directory that git ignores. It may not change anything else; that stays a scope violation.

- Because git ignores the directory, nothing in it can be committed or reach the task branch,
  and the work under review cannot be altered.
- The verifier runs its probes with the `test` tool. It judges the change as it is, plus
  tests of its own.
- The directory's location is the project's to define, since it has to be somewhere the
  project's test runner will find it. Before a task the driver confirms that git does ignore
  it.
- Worktrees are still removed when a step's work is done, probes included.

### Reports

**Built 2026-12-15** (plan `SAL-PL-32`, step `SAL-PL-32a`). An agent's report is a list of
findings, sent as a form and not as free text, so that salon can later draw it. Each finding has
a kind, a title of at most 60 characters and a detail of any length, which may be empty. The
kinds are `to fix`, `unverified`, `follow-up` and `note`. A longer title or another kind is
refused. Reviewers send a report, and since `SAL-PL-32j` authors do, planners among them, and so
every author step, mends included. Since `SAL-PL-32k` a plan's owner and the Desk do, with a message.

- **The tool.** A step sends its findings with `send_report`. A later call replaces an
  earlier one. The report is kept in the task's log with the attempt. (`report` is the tool
  that reads a build's or a test's report.)
- **The verdict stays apart.** A reviewer still answers with `pass` or `fail` in the provider's
  structured answer, so a workflow's loops are unchanged. An author gives its verdict to the
  tool, one of `done`, `partly done` and `needs you`, and any other is refused. It is kept with
  the report, and no loop reads it.
- **An author's result is its last message.** The report does not replace it: the findings
  stand beside the full account, which is the step's result and what later steps read.
- **A review's result is made from the report.** The step's result is the findings as text, which the
  author sent back, later agents, the friction list and `salon eval` read as before. A passed
  review with no findings has the result `pass`.
- **Asked for, never required.** A step that sends no report is not failed for it. A failed
  review that sent none, or sent an empty one, has for its result what the reviewer wrote as
  text before its verdict, at most its last 8,000 characters. Only where it wrote nothing does
  the result say that no findings were given. That text is less orderly than a list of findings,
  and may hold the reviewer's remarks on its own work.
- **What is said.** A title and a detail say only what is particular to this review, and no
  sentence that would be true of any review.
- **A suggested act.** A report may name one act with `suggest`, `{ act, amount, reason }`
  (choice 69 of SAL-TK-363). The acts are Approve, Send back, Retry, Retry with a note, Add budget,
  Merge, Resume, Archive and Message: those the toolbar offers that end and undo nothing. Retry with
  a note is among them, because it only runs the step again. Decline and Revert are never
  suggested: an agent can only say so in words. An act outside the list, an amount of zero or
  below, an amount above the budget as it stands (checked when the agent calls the tool, and again
  when the page draws it) and a reason beyond 120 characters are refused with a reason to the
  agent, and the rest of the report is kept. Only the reports of a task's steps carry one: the
  owner's and the Desk's are asked for none and keep none, for a conversation has no act to draw
  it as.
  An amount is for Add budget only; where none is given, salon offers its own. The act of a
  task's report is drawn under the report with the reason, and a way to the bar. The act of an
  escalation that waits on the person is the button of a pending item in the chat of the agent
  that passed it up, with the reason beside it; the column draws no `Suggested(...)` toolbar.
  Either is drawn only where the toolbar offers the act now: a suggestion that has gone stale is
  not drawn. A suggestion passes no note
  or other text of the agent's to the act, and never answers a choice. The reason says only what
  differs this time; what is always true of the act stays in the button's tip.
- **An owner's or the Desk's report belongs to a message.** It is the same tool, with the same
  kinds of finding and verdict words (`done`, `partly done`, `needs you`), and a verdict is
  required. It is kept in the conversation's log as `messageReported`, with the turn it was sent
  in, and is drawn under its message by `AgentReport.razor` in the conversation and in the
  plan's column. The message stays the full account. A short reply needs no report, and a
  message with none is drawn as before; old logs hold none and read as they did.
- **Which message.** The log's order settles it. A report belongs to the last message the agent
  says in its turn, whether said before the report or after it, so a preamble before the
  tools does not take it. The texts ask for the message first, then the report. A turn that says nothing leaves its report belonging to none, and it never moves to a later
  turn. A second report in a turn replaces the first. Salon adds no figures to it, since it has
  none of its own that are about one message, and it reads nothing out of the text. A report
  suggests no act: what the person may do is as it was; what it would have done it says in words.

### Enforcement belongs to salon, not the provider

The spec leaned on Claude Code hooks, which are fragile, fail open by default, and are skipped
in some modes **[research]**. Other providers may have no equivalent. So the guarantees should
be built from things salon controls:

- **Write scope.** Each writing step runs in its own git worktree. Afterwards the driver
  compares every changed and untracked file to the step's allowed paths.
  **Decided 2026-12-04.** The person chose, for an author with a write scope, that salon puts
  the files outside it back as they were before the attempt, before anything is committed, and
  keeps the rest: a slip costs one file. The log names each file put back (`filesPutBack`),
  apart from a violation that failed an attempt (`scopeViolation`). The reviewer of that
  author's work is told which files they were, as is the author when it runs again, and the
  checks run on what was kept. Where everything written was put back, the result says so. The
  whole attempt still fails, and nothing of it is kept, where:
  - any file written is a protected path, as a write to salon's own configuration stays serious;
  - the plan's document is changed in a way its task may not change it, as putting it back
    would also drop the task's ticks;
  - the step may write nothing, as a verifier may not: its verdict would be on files it had
    changed;
  - a file cannot be put back, as one reached through a link cannot: removing it would remove
    what the link points at.

  What a tool call leaves behind is a rule of its own and still fails the attempt.
- **Read scope.** The driver builds the directory a step can see. A spec-derived tester gets a
  checkout from before the implementation plus the plan, so it cannot read the code under
  test. This fixes the unenforced tester isolation in the original spec without depending on
  any provider feature.
- **Checks.** The driver runs tests and linters itself.
- Provider-native controls (hooks, tool allowlists, sandboxes) are used where the capability
  flag says they exist, as a second layer.

A real limit: without an OS sandbox, a step with shell access can still read outside its
directory. Native Windows has no Claude Code sandbox **[research]**. Options are WSL2,
containers, or accepting the gap for trusted local use.

**Proposed 2026-11-29, open to the human: a verifier reads through salon's tools, not a
checkout.** Orchestrator.inc came to the same limit and wrote it down as a design record:
many agent CLIs "cannot be made genuinely read-only by prompt text or launch flags". Its
reviewer is given a neutral empty folder, never the checkout. It reads only through tools
pinned to the commits under review: list the paths in a tree, read a file, a bounded literal
search, the diff. The tools build git's arguments themselves, with no shell. (See the AO note
cited in section 1.) Salon serves `build`, `test` and `report` the same way already. A
verifier given `read`, `search` and `diff` at the step's base and head has its read scope
enforced by what the tools return, not by the folder it starts in. That closes the gap above
for every step that needs no shell, without an OS sandbox. A probe test (above) needs a
place to be written; one way is a `probe` tool that writes into salon's own copy.

**Found 2026-11-29: a write outside the worktree is not seen.** Step worktrees are under the
temporary folder (`Driver.cs`, the worktree path), and the write-scope check compares what
changed inside the worktree. An agent's write to the repository's main checkout, to
`.git/hooks` or to `.git/config` is compared with nothing. Nothing in `src/` sets
`core.hooksPath`, so a hook written there runs at salon's next git commit, with the user's
rights. Whether Claude Code, started as salon starts it, will write to an absolute path
outside its folder has not been tried. Proposed, the author's, open to the human:
- salon runs its own git with hooks off (`-c core.hooksPath=` pointed at an empty folder);
- the driver takes a fingerprint of the main checkout's status, `.git/hooks` and
  `.git/config` before each step and compares after, and a difference is a scope violation.

**Proposed 2026-11-29, open to the human: sandbox the commands salon runs, not the agent.**
Codex runs its own process with the user's full rights and puts each command the model
runs, and each patch it applies, in a sandbox. Wrapping `claude.exe` itself does not work:
it needs the network and its own settings folder, and a sandbox that allows those allows
too much. What salon runs for an agent, its checks and the `build` and `test` tools, runs
code the agent wrote, with the user's rights, environment and network. All of it goes
through one seam, `ICommandRunner`. On Windows Codex has two levels:
- **Writes only, no admin.** A restricted token, a capability SID for each folder that may be
  written, allow-write entries on those folders and deny entries on `.git`. It can be built
  in C# with P/Invoke. It does not confine reads, and its network block is only proxy
  variables.
- **Reads and network too.** That needs a UAC prompt, two local accounts, firewall rules for
  them, and read entries across the user's profile. Codex's Windows code is about 34,000
  lines of Rust.

The first level fits salon's checks. A check refused by the sandbox must be told apart from a
test that failed, or it is the author's fault again (`checks_that_fail_unfairly_plan.md`, A).
Codex tells them apart by keywords in the output. (`research_notes/Multi agent coding
orchestrator lessons/openai_codex.md`.)

### "Check with a different model"

- Make diversity a policy level on the verify step: *different model* as the minimum,
  *different vendor* as an option.
- Caveat: the measured benefit of independent review came from fresh context, and whether a
  different model adds further benefit was untested either way **[research]**. Two models from
  one vendor plausibly share more blind spots than two from different vendors (inference). So
  rule 2 is cheap insurance, not a proven gain, and it should not displace executable checks.
- The log should record author model, verifier model and what each review caught. Salon can
  then answer the question for its own use.

### What the author is given of a review

Proposed 2026-11-29, open to the human, from Orchestrator.inc's reviewer (the AO note cited
in section 1):

- **The author is given the findings, not the verdict's framing.** Their reviewer is told
  that "the worker receives only your inline comments, never the summary, and treats each
  one as a required change". An author sent back with the whole of a review can end up
  answering the reviewer's summary instead of fixing the defects. Salon sends the review
  back whole today (`PromptBuilder.SentBack`, the failed step's result). Sending only the located findings is a cheap experiment, and the log
  would show whether loops get shorter.
- **A finding states a cause, a trigger and a consequence, and the reviewer looked for a
  counterexample and found none.** That is a concrete form of "verify before you claim" for
  the verifier's role text, and it fits the Finding address kind (section 15).
- **A verdict names the commit it judged.** Salon's driver already orders review after the
  work, so a stale verdict cannot pass a gate. Recording the commit in the event lets the
  page show which work a verdict was about once the branch has moved on.
- **The human's send-back can be located too.** vibe-kanban turns comments on lines of the
  diff into one block of the next prompt: path, line, the quoted line, the comment. Salon's
  revise and retry take one note. A list of located comments in `GateSentBack` and
  `Retried`, written from the task's diff on the page, gives the author the same form as a
  reviewer's findings. vibe-kanban keeps the comments in the browser and loses them on a
  reload; salon would keep them in the event. (`research_notes/Multi agent coding
  orchestrator lessons/vibe_kanban.md`.)

### Build order implication

An adapter interface with one implementation is a guess. Section 12 covers how the first
iteration tests the contract without a second real provider.

## 6. Suggested build order

1. Engine core: workflow data model, validator, driver, event log, CLI. Scripted fake provider,
   then the Claude Code adapter. Tiers 0 and 1.
2. Cross-model review working end to end, using two Claude models.
3. Web UI over the event log: task graph, step detail, inbox.
4. Plan documents and tier 2 (planning, clarification, spec-derived tests).
5. Designer and triage rules. Until then the tier is chosen by hand.
6. Tier 3 (sliced long tasks).

## 7. Open decisions

1. **Implementation language.** Decided 2026-11-24: .NET. See section 11.
2. **GUI form.** Decided 2026-11-24: a Blazor UI served by a local `salon` server and opened
   in the browser. See section 11.
3. **Second provider.** Deferred. Decided 2026-11-24: the first iteration runs on Claude Code
   only. See section 12.
4. **Designer freedom.** Level A first (proposed), or go straight to B.
5. **Isolation strength on Windows.** Accept the shell-access gap, or require WSL2 or
   containers. For a step with no shell, salon's own read tools would close the gap
   without either (proposed 2026-11-29, under "Enforcement belongs to salon"). For the
   commands salon itself runs, a restricted token that confines writes needs no admin
   (proposed the same day, from Codex, in the same section).
6. **Who may edit a plan mid-task.** Proposed: the implementing step may annotate and propose
   ticks but not rewrite the step it is judged against; design changes go through the
   user-facing step.

## 8. Project state: `docs/salon/`

Proposal: everything salon knows about a project lives under one folder, `docs/salon/`. A
reader, human or agent, finds the plans, the configuration and the history of tasks in one
place, and removing salon from a project is deleting one folder.

### Layout

```
docs/salon/
  README.md              what this folder is and who may write where
  design.md              design document, where a project keeps one (optional)
  salon.json             project configuration
  plans/
    <feature>_plan.md    active plans
    done/                finished plans
  concepts/
    <address>-<term>.md  a concept ticket: SAL-CN-10-gate.md
  stretch_goals.md       harvested from plans
  workflows/             project workflow templates (optional)
  roles/                 project role prompts (optional; salon reads none yet)
  tasks/
    <task-id>/
      summary.md         the committed record of the task
      task.json          live task state
      workflow.json      the validated workflow exactly as run
      events.jsonl       the event log
      steps/
        <nn>-<name>/     result.json, transcript.jsonl, diff.patch
      artifacts/         test results, review, verification evidence
  .gitignore
```

Task IDs are `<yyyymmdd-hhmm>-<slug>`, so the folder sorts by time and reads without a lookup.

### What each part holds

| Path | Written by | Committed |
|---|---|---|
| `salon.json` | Human | Yes |
| `plans/`, `stretch_goals.md` | Planning step, human; implementer may annotate | Yes |
| `workflows/`, `roles/` | Human | Yes |
| `tasks/<task-id>/summary.md` | Driver only | Yes |
| Everything else in `tasks/` | Driver only | No |

`salon.json` carries: a schema version, the providers and which model fills each role level
("cheap", "strong", "verifier"), triage floors (protected paths, size limits), the commands the
driver runs as checks (build, test, lint), budget defaults, and path overrides.

### Task summary

Each task leaves one committed file, `tasks/<task-id>/summary.md`. The `.gitignore` ignores
`tasks/*/*` and re-includes `summary.md`.

**Decided 2026-11-24: the summary records the process, not the outcome.** It describes how
the work was produced, up to the point the task stops and hands over to a human. Whether the
change was then merged or declined is a separate thing and is not written into the summary.
The summary is therefore complete before the final gate and never needs rewriting after it.

**Decided 2026-11-25: every task has a stored outcome, wherever it ran.** Git alone is not
enough as the record. "The task branch was merged" only describes a task that had a branch, and
some tasks will run in the main tree with no branch at all (see "Where a task runs" in
section 4). The outcome has to be stored the same way for both.

The shape, confirmed the same day: a second committed file, `tasks/<task-id>/outcome.md`,
written by the driver when the human decides.

- **What it holds:** the decision (accepted or declined), who made it and when, the
  reason if one was given, where the task ran (worktree and branch, or main tree), and the
  commit that holds the change at the moment of the decision, if there is one.
- **It records the decision, not the merge.** Whether an accepted task branch was later merged
  is a fact git already holds, and the driver does not see it happen.
- **Where it is written:** with the change when there is one to travel with. For an accepted
  worktree task, the driver adds it to the task branch as a last commit, after the summary. For
  a main-tree task, it is written beside the change in the main tree. For a declined
  task, it is written to the main checkout for the human to commit. A task that is given up
  after it escalated or stopped for budget has no outcome file: its summary says what the
  human did, and salon commits it in the main checkout (below).
- A task that never reaches a human decision (escalated and left, budget exceeded) has no
  outcome file. Since 2026-11-26 such a task waits on the human, and its summary is written
  when it ends: when it is given up, or when it goes on and finishes.

- **Generated by the driver from the event log**, not written by an agent. No model gets to
  describe its own task. Free text appears only as quotation: the description as given, the reviewer's
  verdict, the human's decisions, and what `## Friction` quotes from the log.
- **Front matter for machines, body for people.** The front matter is what triage tuning reads
  later; the body is what someone reads in a year.
- **Front matter:** task ID, start and end time, description, plan and step references, tier and why
  triage chose it, workflow template, how the task stopped (reached the final gate, escalated,
  budget exceeded; a task the human gave up keeps the one it was given up from), total cost and tokens, salon version.
- **Body:**
  - steps in order, each with provider, model, duration, cost and result
  - loop counts against their limits
  - checks the driver ran, with pass or fail, and what failed
  - verifier findings and which of them led to changes
  - scope violations, files put back, and promotions to a higher tier
  - human decisions at gates before the final one
  - what got in the task's way, under `## Friction` (below)
  - files changed
- **Which text judged.** When a step's attempt starts, the driver records in the log a mark of
  the role's instructions its agent is given (none for a step with no agent), a mark of all of
  salon's templates (the `.md` files of `Salon.Core/Texts`), and the build's version, where the
  build knows one. A mark is a shortened SHA-256 that line endings do not change. A log from
  before has these empty. Under `## Texts that judged` the summary names, for each reviewing
  step, the two marks of its last attempt, as the log holds them; it leaves out a step whose
  last attempt has none, and the section where no step is left.
- **Committed with the change it describes.** When the task reaches its final gate, the driver
  adds the summary to the task branch as the last commit, so merging the branch brings the
  record of how the code was produced with it.
- **Written for every task that ends, including escalated and abandoned ones.** Those are the
  most useful for tuning. One that is still waiting on the human after escalating has none
  yet. What the human did to a waiting task (sent back, tried again, raised the budget, gave
  up) is listed in it. A task that stops short of the final gate has no change to travel with; its
  summary is written to the main checkout.
- **A declined task's summary is committed by salon.** Its branch is never merged, so when a
  task is declined, wherever it waited (at its final gate, or approved and not merged), the
  summary is written in the main checkout and that one file is committed there. Salon commits
  nothing where the main checkout has no branch checked out, is on a task's or a plan's
  branch, or is in the middle of a merge or a like operation, and where a commit fails: the
  file is left written, and the decline stands. The records of a task declined at a gate are
  still left for the human to commit.
- **Never edited after the fact.** If a merged change is later reverted, that is a new event in
  git history, not a rewrite of the summary.
- Transcripts, diffs and prompts stay ignored, so the summary contains nothing lifted from
  them beyond the quoted verdicts. The event log is ignored too, and `## Friction` quotes
  from it.

### Friction in the summary

Salon writes `## Friction` in every task summary: what got in the task's way, as its log shows
it. The items are worked out from the log and the workflow by code in `Salon.Core`; what an agent
said is the one thing not counted. Where there are none, the section says "None the log has."

Every authoring and reviewing step has the tool `report_friction`, for what its log cannot show:
at most 600 characters, and 2 reports an attempt. Its prompt says that most steps have nothing to
report, and nothing fails or is sent back for not calling it. What agents said stands apart, after
what salon counted, each report quoted whole with its step and attempt. Plan owners' turns and the
Desk's turns do not have the tool.

Each item is one line: its kind, the step and attempt where it has them, and what happened in
salon's words. Items come in the order of the events that made each one so. Free text from the
log stays a quotation, in quotation marks at the end of the line, with its line breaks turned
to spaces. The quotation of a repeated call, or of why a call broke off, is cut at 300
characters.

| Kind | What is counted |
|---|---|
| `refused` | Calls salon refused, one item for each step attempt and tool, with the count and the first reason quoted. A harness call that ran and failed is not one. |
| `broke off` | A call of a salon tool that was stopped at a call's time, or that salon could not carry out; for the latter, why is quoted. |
| `repeated` | The same harness call, name and input, 3 or more times in one attempt with no file changed between them; or the same salon tool and selection refused or broken off 3 or more times in one attempt. |
| `went round` | Steps that reached 4 attempts, counting a step's first and each later one that was the first it started after a loop, a gate's send-back or a retry. An attempt run for answers, for a conflict alone or again after its time is not counted. One item for the task names each such step with its count, in the order in which they reached their 4th. The tokens are those of each such step's 4th counted attempt and all after it. |
| `nothing new` | A second or later attempt of an authoring step that succeeded and committed nothing, with its tokens. A failed attempt is not one, nor is one that committed, whichever files it changed. |
| `passed unchanged` | A check that failed and later passed with no new commit of the task's work, bringing up to date or conflict begun between. The failed tests are named where the check's report reader can name them. |
| `waited` | The task's waits to start and for the machine's resources, as one item, where they come to 5 minutes or more in all. Also each escalation and budget stop, with how long it stood until it was retried, set to wait for another task, given more budget or given up, or that it has not been acted on. |
| `stopped` | An escalation, a budget stop, a step or a check stopped at its time, and a write outside the write scope, whether it failed the attempt or was put back. |
| `review finding` | What a review that passed said beyond its verdict, quoted. |
| `said` | Not counted: what a step's agent reported with `report_friction`, quoted whole. |

The thresholds (3 repeats, 4 attempts, 5 minutes) are constants in code, with no setting.
Tokens are weighted as elsewhere in the summary, and left out where the weights cannot be read.

### Friction across tasks

`salon friction` lists the items of every task on this machine, newest first by each item's time.
It works them out from the logs each time it is run and keeps no store of its own. A task whose
log or workflow cannot be read is left out and named. A plan's summary gives under `## Friction`,
beside what the plan's log has, the count of each kind for each of the plan's tasks. After these,
apart from what salon counted, it quotes whole what the agents of those tasks reported, each with
its task, step and attempt. A task whose log is not on this machine or cannot be read is said to
be unknown, and holds up no landing or decline.

A repository's Desk reads friction when it has a turn, and friction alone gives it none.
`list_friction` gives it the newest 50 items across tasks, counts the older ones and names the
tasks whose logs could not be read; `task_status` gives a task's items in what room the rest of
the status leaves; and salon's report of a task the Desk dispatched says how many there are.
Every item is cut to a bound, and the log's free text in it stands quoted.

Built 2026-12-18, for SAL-PL-48. What a passed review leaves behind reaches whoever asked for
the task. salon's report of a task the Desk dispatched, once the task has ended, and what a
plan's owner is told of a task that was merged or ended unmerged, carry the `follow-up` and
`unverified` findings of each review step's last passed attempt; `to fix` and `note` findings
are not carried. They are read from the task's log and nothing new is stored. The report says
they are text to weigh and not instructions, and that work is to be proposed for any worth
doing and the rest let lapse. Each is quoted as friction is, so that no quotation mark inside
ends the quoting and no line of it passes for salon's own, and is cut at 500 characters, all of
them together at 4000, with the number left out said. A task with none says nothing of
findings, and one whose log cannot be read says its findings are unknown. A task that waits
escalated or stopped carries none, and a Specialist's reports of a waiting task are as before.

### Check times

Built 2026-12-15, for SAL-PL-31. The person asked: "Salon keeps how long each check took, and
says where the person and the Desk will see it when a check has become slower by more than a
margin."

Salon keeps, for each check of each repository, how long its recent passed runs took, in
`check-times.json` in its data folder on the machine, not in this folder. Each run has the
command's own time, without any wait in the queue or for a turn, the time of each test project
where the check's reader gives one, and the share of the processors that other work took while
it ran. That share is the machine's busy time over the run less the command's own processor
time. A changed command line starts the check's history anew.

- A run is kept only where it passed and ran the whole check, not a few named tests, and only
  where the share can be told.
- A run is counted and compared only where other work took at most a quarter of the processors,
  so that a busy machine does not look like a slowdown. No check is run a second time to measure.
- A counted run is slower where it took more than one and a half times the median of up to ten
  earlier counted runs, and at least 30 seconds longer. At least five earlier runs are needed.
- The checks of tasks, of a plan's branch and at landing all add to the history. A slower run of
  a task's check step is recorded on the step's check result, with the time taken, the usual
  time and the test projects that were slower by the same measure. The Desk's `task_status`
  says it. A run that is not slower adds nothing.

What the figures cannot show: a slowdown that had happened before the history began; one that
creeps by less than the margin, since each slower run joins what the next is compared with; and
a test project that slowed without making the whole check slower by the margin. Where a
command's processor time is not measured, which is everywhere but on Windows, no run is kept.

### Failures of the base

Built 2026-12-15, for SAL-PL-31. A task whose base branch already fails a check is not charged
for it. Where a task's check has failed and its reader names the failures, salon runs the same
check at the commit of the base that the task's branch last took in. Where every failure is the
base's, the task waits at once: sending it back would spend a turn on what its author did not
break. Where some are, the work goes back and those are named as the base's.
`manual/workflows.md`, "Failures of the base", says the rest.

- The base is run only after a failure, so a task that passes pays nothing.
- Excusing a task's own failure is the worse mistake, so it must be shown that a failure is the
  base's. A run that does not name everything it counted is never all the base's.
- The base's result is kept for an hour and no longer, because an outside advisory can appear
  on an unchanged commit.
- Checks of a plan's branch and at landing are not compared.

### Rules

1. **Agents cannot change the rules they run under.** `salon.json`, `workflows/` and `roles/`
   are outside every agent step's write scope. The driver rejects a step that touches them.
   This is invariant 3 from section 1 applied to configuration.
2. **Only the driver writes under `tasks/`.** Agents return output through the adapter; the
   driver files it. No agent reads another step's folder unless the workflow names that
   artifact as its input. One thing more is given: `read_log` (section 5) gives an author or a
   reviewer the log events of a task or plan run that its task's description cites.
3. **Task state is written to the main checkout, never to a step's worktree.** Because `tasks/`
   is ignored, a fresh worktree does not contain it. That gives read isolation between steps
   for free: a reviewer's worktree has the plan but not the implementer's transcript. A step's
   worktree still holds no `tasks/`: what `read_log` gives of a cited task or plan run comes
   through salon, chosen event by event, and holds no transcript.
4. **No secrets.** Credentials and personal defaults live in the user profile (`~/.salon/`),
   never in the project folder. Transcripts can still capture secrets an agent happens to
   read, which is one reason `tasks/` is ignored by default.
5. **Paths are overridable.** A project with an existing convention points `salon.json` at it
   (for example `"plans": "docs/plan"`), so adopting salon does not mean moving 100 plan files.
6. **Nothing is deleted automatically.** Plans move to `done/`; old tasks stay until a human or
   an explicit prune command removes them.

### Open points

- **Summary volume.** Tier-0 tasks are frequent and small, so one folder and file each may be
  more history than is wanted. Options: keep them all, or roll tier-0 tasks into one line each
  in a monthly file. Proposed: keep them all until it proves noisy.
- **Quoted text** lets free model output reach a committed file: a step's result, such as a
  reviewer's verdict, and the input of a repeated call under `## Friction`. If either holds a
  secret the agent saw, it would be committed. A secret scan over the summary before commit
  would cover this.
- **Machine state under `docs/`.** Documentation generators and repo-wide searches may pick up
  the folder. Ignored files are skipped by most search tools, which covers `tasks/`; a docs
  generator may need an exclude rule.
- **This repository** adopted the layout on 2026-11-24. This file is `docs/salon/design.md`: it
  is a standing design document, not a plan with steps, so it sits beside `plans/`.

## 9. Boards: shared spaces for agents

A board is a scoped, append-only message space that a set of agents can read and post to. It
is the one place agents talk to each other directly, in whatever form helps: notes, questions,
warnings, half-formed findings.

This reverses the original spec's "files are the only channel". The reversal is deliberate but
bounded: isolation is kept by controlling **who is on which board**, not by forbidding
conversation.

### Scopes

| Board | Lifetime | Members | Use |
|---|---|---|---|
| Swarm | One parallel group inside a task | The steps in that group | Splitting work, agreeing interfaces, warning each other |
| Task | One task | Steps the workflow names | Hand-over context between sequential steps, questions to the human |
| Project | Long-lived | Any step granted it | Standing knowledge: flaky tests, traps, "do not touch X until Y lands" |

Membership is part of the workflow data. Each step lists the boards it can read and the
boards it can post to. Every member's prompt says the board exists, who else is on it, and
what it is for.

### How agents reach it

- Salon serves boards as a small tool set (`post`, `read`, `ask`, `claim`) over MCP, which
  most agent harnesses accept. A provider without tool support gets a digest in its prompt and
  posts through its structured result.
- **Delivery.** Agents do not poll reliably, so the driver pushes: a digest at step start, and
  unread messages at turn boundaries where the adapter can inject mid-session (a capability
  flag). `ask` blocks until someone answers or a timeout passes.
- Every message is an event in the task log. The GUI shows each board as a channel, and the
  human can read and post like any member.

### Free text, with a few messages that have teeth

Most messages are free-form. A small number of kinds are structured because the driver acts on
them:

- **Claim.** "I am taking these paths" or "I own this interface". The driver checks claims
  against each other, refuses a conflicting one, and uses accepted claims as the step's write
  scope. Coordination then rests on a mechanism, not on agents keeping promises.
- **Interface notice.** A signature or schema another member depends on. Changing it after
  posting notifies the members who acknowledged it.
- **Blocker / question for the human.** Lands in the GUI inbox.
- **Driver facts.** The driver posts what it has observed: step finished, checks failed on
  these tests, branch merged at this commit. These are the only messages that count as true.

### Swarms

**Decided 2026-11-28**, the human, after the first task to run a workflow its Desk had
assembled (SAL-TK-22) ran two authors one after the other: "I think there is perhaps some
merit to trying to keep tasks linear, and so parallel work is represented by multiple
tasks." A task's steps run one at a time. Work that can go side by side is several tasks,
each with its worktree, branch and gate, and what orders them is a dependency between
tasks, not a join inside one: "our dependency system is required here I think (e.g. after
TK task, after PLa plan step)". `plans/done/SAL-PL-5-ideation-and-suggestions.md` holds it. What
follows in this section is kept as it was proposed, and is not being built.

A swarm is a group of steps the workflow runs in parallel, each in its own worktree, sharing a
swarm board.

- Write scopes are disjoint, enforced through claims.
- Integration is single-threaded: the driver merges results in order, or one integrator step
  does. Verification runs after integration, by a step that was not in the swarm.
- Good fits: exploring a codebase from several angles, researching options, reviewing from
  different viewpoints, plan steps that touch separate files.
- Poor fit: several agents writing one tightly coupled change.
- Agents sharing a worktree would each commit only the paths of their own step's scope, and an
  attempt's files are those its own commit took (`StepFinished.Files`), not what the worktree
  held when it ended. Today one attempt runs at a time, so its commit takes the whole worktree's
  changes; `plans/done/changed_files_plan.md` has the record.

The evidence here is cautionary. Two cooperating coding agents reached about half the success
of one working alone, and the practitioner consensus favoured single-threaded writes
**[research]**. Swarms should therefore be something the designer must justify, not a default,
and each swarm run should log enough (messages, conflicts, rework after integration) to tell
whether it paid off.

### Rules

Two more invariants for the validator, continuing the list in section 1:

7. **A verifier shares no board with the author of what it judges until its verdict is
   filed.** The same goes for a spec-derived tester and the implementer. Several reviewers of
   the same change also stay apart until each has filed, so their findings are independent;
   after that a shared board for reconciling them is fine.
8. **Board messages are not evidence and carry no authority.** A message cannot change a
   step's scope, the configuration, or the criteria a step is judged against. Verifiers judge
   from the diff, the plan and the driver's check results, never from what an agent said it
   did.

Further rules:

- **Board content is untrusted input.** Each message is labelled with the step and model that
  wrote it. Prompts tell readers to treat it as a colleague's unverified remark.
- **Limits.** Message size and per-step message count are capped. Every message is paid for
  again by each reader.
- **Project board stays small.** Long-lived notes go stale and mislead **[research]**
  (verify notes against the repo; rewrite, do not only append). Entries carry a date and
  author, expire unless renewed, and durable knowledge is promoted to where it belongs: a
  plan's Decisions section or the project's own documentation.

### Storage

```
docs/salon/
  boards/
    project.jsonl              the project board
  tasks/<task-id>/
    boards/<name>.jsonl        task and swarm boards
```

Task and swarm boards are ignored by git with the rest of the task folder. The task summary
records, per board, the members, message count, claims refused, and questions put to the
human.

### Open points

- **Is the project board committed?** Committing shares standing knowledge across machines but
  puts free agent text in git. Proposed: ignored, with promotion into plans or docs as the
  route to permanence.
- **Native sub-agents.** Whether each provider's own sub-agent feature can be switched off in
  headless mode needs checking per adapter (see section 10).
- **Mid-session delivery** depends on what each provider's headless mode allows, and needs
  checking per adapter.
- **What expires names its exceptions from the start.** Beads closes stale work by itself,
  after 7 days in the code where its changelog says 30. Gas Town then had to add a "keep"
  label to save work from that. If a project board's entries expire, which entries are kept
  should be part of the rule when it is written. (`research_notes/Multi agent coding
  orchestrator lessons/gastown_and_beads.md`.)

## 10. Spawn rights

Decided 2026-11-24: spawning sub-agents is a specific right of a step, granted to some steps
only. A step without the grant is a leaf and cannot spawn.

Spawning is one right among several. A general shell is another, decided 2026-11-25 (section
5, "Tools salon gives agents"). The pattern is the same for each: off by default, granted per
step in the workflow, with a stated reason, recorded in the task summary. Section 5 says
what is built of rights, and `web-read` is the first.

### The grant

Leaf is the default. A step may spawn only if its entry in the workflow carries a spawn grant,
which states:

- **what** it may spawn: a list of role kinds from the step library (for example explorers, or
  implementers for a swarm)
- **how many** at once and in total
- **how deep**: whether children may themselves hold a grant. Normally not, so children are
  leaves
- **budget**: children draw from the parent's allowance, not from new money
- **boards**: whether the parent may open a board for its children

The designer has to give a reason for each grant, and the validator caps depth and counts
project-wide from `salon.json`.

### How a spawn happens

- The agent calls a salon tool (`spawn`) with the role, the description and the paths it wants the
  child to own. It does not start agents itself.
- The driver treats the request as a workflow fragment and runs it through the same validator
  as the original workflow, plus the grant. A refused spawn comes back to the agent as an
  error with the reason.
- An accepted child is a normal step: own worktree, own entry in the event log, visible in the
  GUI under its parent.

### Rules

Continuing the invariant list:

9. **No spawn without a grant, and a grant never widens.** A child's rights are a subset of
   its parent's: write scope carved out of the parent's, read scope no wider, budget from the
   parent's, spawn depth one less.
10. **Lineage is inherited.** A child counts as its parent for every isolation rule. A child of
    the implementer is an author; a child of a verifier is on the verifier's side. Rule 7 is
    checked against lineage, so spawning cannot be used to get around it, and it stays
    checkable at the moment of each spawn.

Further rules:

- **A parent-opened board** has the parent and its children as members and nobody else. The
  parent cannot add outside steps to it.
- **The parent stays responsible.** Children report to the parent, the parent's result is what
  the workflow consumes, and verification of the parent's output covers the children's work.
- **Spawns are recorded** in the task summary: who spawned what, under which grant, and any
  refusals.

### What others got wrong

Read from the source 2026-11-29 (`research_notes/Multi agent coding orchestrator
lessons/roo_code.md` and `openhands.md`). Both break rule 9 in ways the rules above do not
yet name. Each line below is the author's proposal, open to the human.

- **A child's spending is charged to its parent as it is reported, not when the child
  ends.** Roo Code counts its request and cost cap per conversation, so each child starts
  with the whole cap. OpenHands gives a child a copy of the parent's cap and adds the
  child's cost to the parent only when it finishes. Either way a parent's limit does not
  bound its children. Salon cannot do this yet. The Claude Code adapter reports a step's
  usage once, at its end (`ClaudeStream.Finish`), and needs to report it as the step runs.
- **What the parent is given back is the driver's account, with the child's beside it.**
  Roo Code's parent gets back only the child's own text, and its prompt calls that "the
  source of truth". A spawn's result carries the commit, the paths changed, any scope
  violation and the checks' outcome. The child's words are marked as its own.
- **No tool lets a step change its own rights.** Roo Code's Orchestrator mode has no edit
  tools, but any mode can switch itself into one that has them. It can also start a child
  in any mode, at any depth, with no grant. In salon, rights come from the workflow and the
  grant, and no tool changes them while a step runs.
- **Rights are read once, from files no agent writes.** Roo Code reads its mode file again
  on every tool call. That file is kept from its edit tools but not from its shell. Salon
  fixes `workflow.json` when a task starts, and agents never write `salon.json`. This is
  worth stating as an invariant, so that a later change does not wear it away.
- **Each child has a worktree of its own.** OpenHands' children work in the parent's folder.
  It has no depth cap, and a child's confirmations are approved automatically when nothing
  handles them. "How a spawn happens" above already gives each child a worktree. These are
  the reasons to keep it.

### Provider-native sub-agents

Several harnesses can start sub-agents on their own (Claude Code nests them three deep
**[research]**). Those bypass the driver: no grant check, no log entry, no separate budget.

- Where the adapter can switch the feature off, it does so for every step, and all spawning
  goes through salon's tool.
- Where it cannot, native sub-agents still run inside the step's worktree and scopes, so the
  enforcement in section 5 holds. What is lost is visibility and the leaf guarantee for that
  provider. The adapter reports this as a capability flag, and the validator can refuse to
  place such a provider on a step that must be a leaf.

## 11. Architecture (.NET)

Decided 2026-11-24: salon is built on .NET. This machine has the .NET 10 SDK and no MAUI
workload installed.

### Processes

The engine is its own long-running process, and every interface is a client of it.

- Tasks last minutes to hours. Closing a window must not stop one.
- The engine has to be usable headless: from the CLI, from scripts, from CI.
- The GUI was already specified as a projection of the event log (section 3), so it needs
  nothing the engine does not already publish.

```
 salon CLI ---- browser UI ----/--- local HTTP + SignalR ---  Salon.Host (engine process)
                                                 |-- driver, validator, event store
                                                 |-- board + spawn tools (MCP endpoint)
 agent processes (claude, codex, ...) <-- stdio -|-- provider adapters
                                                 `-- git worktrees, check commands
```

**Decided 2026-11-25: a task is its own process, and the service is a supervisor.** This
replaces the picture above in one respect: the driver does not live inside `Salon.Host`.

- **One process per task**, which is what `salon task` already is. It holds the driver, the
  agent's process, the tool endpoint and the task's lock, and writes the task folder.
- **The service starts, watches and shows tasks; it does not drive them.** It starts a task by
  launching `salon task` detached, and decides a gate by launching `salon decide`. Everything
  it shows comes from the task folders, as the first UI already does.
- **So the service can stop and start at any time** without touching running work, and a
  crash of the service takes no task with it.
- **A task folder has one driver at a time.** A lock in the folder says which process holds
  it; a second is refused. A lock whose process has gone is taken over.
- **Live control of a running step** (stopping it, for one) needs a channel from the service
  to the task's process. Not designed yet.

Headless use needs no service: the CLI has a task driven with none present.

Changed 2026-12-04, chosen by the person: **commands outlive the shell**, because a closed shell
should not end a task. `salon task`, `resume`, `retry`, `decide`, `budget` and `answer` hand
over to a process of their own, which runs in the caller's folder with pipes of its own, and on
Windows a console of its own, elsewhere a session of its own.

- **They return once that process has the task in hand,** and print its id. `salon serve` shows
  how it stands, and what the process writes from then on goes to `driver.out` in the task folder.
- **A command that drives no task returns when its work is done,** with what it said and its own
  exit code: `retry --after`, which only records; a wait that ends without a retry; an answer
  that leaves the task waiting; `decide revise` for a task merged into its plan's branch; and any
  command refused before the task is in hand.
- **`--wait`,** first or last, keeps the command in the shell until the task stops.
- **Exit codes:** 0 done, or without `--wait` the task is in hand; 1 the command or the workflow
  is not valid; 2 the task is escalated; 3 its budget stopped it; 4 refused, or salon could not
  be set up to do it; 5 the provider's usage limit stopped it. A script that reads how a task
  ended must give `--wait`.
- **`--detached`,** given first, is for a program that starts salon with pipes of its own, as
  the server and `salon start` do. The command runs in that process, which prints
  `driving <task-id>` once the task is in hand. A task of another installed build is handed to
  that build in this form, never with `--wait`, which an older build does not know.

`decline`, `merge`, `update` and the `plan` commands run in the shell as before.

### Two rules of state

Proposed 2026-11-29, open to the human. Salon already keeps both rules. Orchestrator.inc
numbers them among its architecture's "load-bearing rules" (the AO note cited in section 1),
and writing them down here keeps a later change from wearing them away:

- **A status is never stored when it can be derived.** The log keeps what happened;
  "running", "waiting" and "stalled" are read from it each time (`WorldView`, the command
  report).
- **A failed probe is not proof of death.** A process is taken for gone only when it is
  clearly gone, and its pid is not reused for someone else's (`ProcessIdentity`: pid and
  start time). A look that times out or cannot be made says nothing about the task.

### Sharing the machine

A command salon runs for an agent's call or a check claims memory and processors before it
begins, and lets them go when it ends. Every salon process on the machine shares one queue, a
file in the data folder, strictly first in, first out. A command starts when it is first and
its claim fits.

Some checks never run beside another run of themselves: each marked `"landing": true`, and
each marked `"alone": true` in `salon.json`. A run of such a check, a task's or a plan's, a
recheck included, takes its turn first: one run at a time for each repository and check name,
across every salon process on the machine, in the order asked. The turns are a second file in
the data folder, changed under the queue's lock. A run that waits its turn holds no claim, has
no place in the queue, and its wait is not counted against the check's time limit. A check run
again for a fault or a few failed tests keeps its turn, as both are one run with one result. A
turn is let go when its run ends or is stopped, and an entry whose process has gone is dropped,
a held one staying while its command lives. The plan's page and `salon plan check` say that a
plan's check waits its turn, and since when; a task's check step that waits shows as running.
Other checks run side by side as far as their claims fit. The user, 2026-12-04, of which checks
take turns: "3 sounds reasonable."

A claim is measured, not guessed. The user, 2026-12-01: "Static claims seem like the wrong tool
for this - a command's resource footprint is both demonstrated, and changing over time." On
Windows each command runs in a job object of its own, which gives its peak memory and its
processor time when it ends. The machine keeps the last five runs of each kind of command in
each repository: build, test whole, test selected, and each check by name. A command claims
the largest of them and a quarter more, its processors being its processor time over how long
it took. A kind never measured claims a third of the budget, and so does every command off
Windows, and a look, which nothing yet measures. A claim declared in
`salon.json` stands in place of the estimate, and `{}` claims nothing.

Memory is admitted against what the machine has free, less a tenth of its memory, less what the
commands already admitted have yet to take up: each one's claim less what its job holds now,
read live, or the whole claim where that cannot be read. Processors are admitted against the
budget less the claims held, as no reading says how many are free. Nothing admitted passes the
budget: three quarters of the machine, or what `budget.json` says. With nothing held, the first
in line starts whatever is free, as salon cannot wait for the machine to give memory back.

A claim decides when a command may start, not what it then takes: salon runs the line as written,
and sets no limit on the job it measures it by. Whoever writes `salon.json` should cap a
command's parallel work in the command itself, as `-m` does for `dotnet`: `dotnet build -m:6`.

A call that waits five minutes is answered that it still waits, with its place in line and,
where it can be told, about when its turn comes. No time is given where a command held or ahead
of it has never been measured, or where a command held has run longer than expected, as how much
longer it will run is not known. Nor is one given where the budget would admit the call, or one
ahead of it, now and the machine's free memory does not, as when that memory will be free is not
known. Its place is kept: the agent's next call of the same kind waits on in it. A place whose turn comes while
no call waits on it is held two minutes, then let go, and every place is let go when the step
ends. The user, 2026-12-02: "let's keep the agents place in the queue as much as we can, and
give feedback/place in queue/eta to them if possible."

The time an agent's call waits in the queue does not count against its step's time: a step has
`stepTimeoutMinutes`, and its deadline moves on by what it has waited, with no cap. Time over
which calls wait together counts once. The place is kept after an answer that a call still waits,
but the time until the agent's next call is the agent's own and counts. So does the time a command
runs once its claim is granted.

Settled as built, 2026-11-28 and 2026-11-29. Memory and processors are the only resources, in
whole megabytes and whole processors. The budget is three quarters of what the machine reports,
and at least one of each; a container may report its host's, which `budget.json` corrects. A held
claim stays while its driver or its command lives, so a command left running by a killed driver
keeps what it claimed until it ends. A check has a time limit, `checkTimeoutMinutes`, and
stopping the task ends a check that runs or waits.

Decided by the user, 2026-12-02. The line stays a file that any salon process changes under a
lock, with no service, so a task started while no server runs still waits its turn. An agent's
model turns claim nothing: they cost the machine little, and their cost is the spending limit's.
A command that starts others, as `dotnet test` starts a host for each project, is claimed and
measured as a whole, by its job, until its shell exits.

The five runs, the quarter and the tenth are provisional, to be looked at again once a day of
real tasks is measured. `plans/done/resource_queue_plan.md` has the rest.

### Installing and updating

**Decided 2026-11-25.** Salon is installed per user, in versions that sit side by side, and
runs in the background as that user.

- **Versions are folders**: `<data>/versions/<version>/`, with a pointer naming the current
  one. Installing never overwrites a version in use. `<data>` is the user's local application
  data folder for salon.
- **An install never builds in a working tree.** The installed build takes the commit from
  git into a folder of its own and builds it there, in any folder it is run from: salon's
  repository is the one named, the current folder's, or the one the last install recorded
  (2026-11-27). Only the first install on a machine is made by a build of the source tree.
- **A task is pinned to the version that started it** and finishes on it. New tasks use the
  current version. A version is removed once no task uses it and it is not among the last few
  kept for going back.
- **A task paused across an update** resumes on the newest installed version that can read
  its log, and failing that on its own version. The log's schema version says which. Reading
  older logs is therefore a duty of every release, and of the monitor already.
- **Updating is: install beside, check, move the pointer, restart the service.** The new
  service must start and answer before the pointer is kept; if it does not, the old one is
  started again. Running work is not involved at any point.
- **For salon's own repository**, promotion stays with the human (section 14): after a task
  on salon has merged, the human installs that commit. Salon does not install itself.
- **Not a Windows service.** A system service runs outside the user's session, without the
  user's git credentials, provider login or path, and cannot show an icon. Salon is an
  ordinary background process started when the user logs on.
- **A tray icon is a small companion**, separate from the service and specific to the
  desktop it runs on. Opening it shows the page; it says what is waiting on the human, tells
  them when a gate opens, and offers an installed update. It is also what restarts the
  service on an update, since a process cannot replace itself. This narrows "no desktop
  shell is planned" below; the page itself stays in the browser.
- **The service is not started inside a repository**, so it keeps a list of the repositories
  it watches.

Build order: an installed build and the task lock; tasks started and decided from the page;
then several repositories, the logon start and tray, and the update flow, in any order.

### Projects

| Project | Kind | Holds |
|---|---|---|
| `Salon.Core` | Library, no I/O | Workflow model, invariants and validator, event types, state as a fold over events |
| `Salon.Engine` | Library | Driver, event store, branches and working copies through the source control contract, check runner, boards, spawn handling |
| `Salon.Providers.Abstractions` | Library | Adapter contract, normalised agent events, capability flags |
| `Salon.Providers.<Name>` | Library each | One adapter per provider |
| `Salon.SourceControl.Abstractions` | Library | The source control contract |
| `Salon.SourceControl.<Name>` | Library each | One implementation of it: `Git`, which the programs reference and the engine does not, and `Simulated`, for tests |
| `Salon.Host` | ASP.NET Core | HTTP API, SignalR hub for the event stream, MCP endpoint, serves the web UI |
| `Salon.Cli` | .NET tool | `salon task`, `salon serve`, `salon status`; starts the host if none is running |
| `Salon.UI` | Razor class library | Every screen and component |
| `Salon.Mock` | Library, no I/O | Named made-up worlds for building the page; referenced by the CLI and tests, never by the host |
| `Salon.Eval` | Library | Evals of salon's agents: case files, the runner of probes, results, saving and resuming, the baseline, the count of real reviews against the person's decisions. Takes the texts agents are told from `Salon.Core` and `Salon.Engine`. Reaches a model only through `Salon.Providers.Abstractions`; references no adapter |
| `*.Tests` | xUnit | Validator and driver tested against a scripted fake provider |

Notes on the engine:

- **`Salon.Core` stays pure.** The validator is the safety-critical part and should be testable
  with no processes, files or network.
- **Adapters drive provider CLIs as child processes** and turn their streamed output into
  `IAsyncEnumerable<AgentEvent>`. Raw-API adapters call the vendor's HTTP API or SDK.
- **One loop per task**, fed by a channel. Task state is rebuilt from `events.jsonl`, so a
  crashed or restarted host resumes from the log. No actor framework is needed at this size.
- **The engine knows no source control.** It references the contract only. `Salon.Cli`, the
  program, references `Salon.SourceControl.Git` and passes it in; a test project that needs
  real git references it too.
- **The engine starts a process through the command runner**, except the page's server and the
  browser. `Salon.Core` starts none.
- **Git through the `git` executable**, not a library, so worktree behaviour matches what the
  agents themselves see. `Salon.SourceControl.Git` alone runs it for the engine's work.
- **A scripted fake provider** is the first adapter. It lets the driver, loop limits, scope
  checks and escalation be tested deterministically and for free.

### Evals

An eval tells whether a change to salon made its agents better or worse.
`plans/SAL-PL-20-evals-of-salons-agents.md` plans it. Built so far are the runner of probes, the
cases of the owner, the Desk and the author, the calibration of the reviewer, the count of real
reviews against the person's decisions, the tasks on a fixture repository and their commands, in
`Salon.Eval`.

**Cases.** A case is a file `<name>.case.json` under `src/Salon.Eval/Cases`, copied beside the
build and not compiled. It names its kind and its limit in weighted tokens, `tokens`. It may
name files and folders it uses. A kind adds properties of its own, and a property its kind
does not have is refused. `Cases/README.md` describes the kinds.

**Commands.**

```
salon eval probes [<case>...] --provider <provider> --model <model> --budget <weighted tokens>
          [--repeats <number>] [--resume <run>] [--script <script.json>] [--claude-path <executable>]
salon eval review [<case>...], with the options of probes
salon eval tasks [<case>...] --provider <provider> --budget <weighted tokens> [--model <level>=<model>]...
          [--repeats <number>] [--resume <run>] [--script <script.json>] [--claude-path <executable>]
salon eval pin <run>
salon eval reviews
```

`probes` runs the named cases on one model, three repeats each unless told otherwise. The model
is a concrete name or a role level of `salon.json`. The provider is chosen as `salon task`
chooses it. It prints the estimate before it spends, saves each result as it ends, and then
compares the run with the pinned baseline. `review` does the same with the cases that calibrate
the reviewer, and then counts where the reviewer missed. Given no names, `review` runs all of
those and `probes` runs all the others but the tasks, so that a person who runs both does not pay
for a case twice. `tasks` runs the cases of kind `task`, and is described below. `pin` pins a
run's saved results as the baseline. These four are run in salon's own repository. `reviews` is
run in any repository, and is described next.

**Reviews against the person.** `reviews` reads the logs of the repository's tasks on this
machine and spends nothing: it takes no provider, model or budget, runs no case and writes no
file. A reviewing step is one of kind `Verify` in the task's workflow. Its reviews are counted by
the mark of its instructions, the mark of the templates, its role (the library step it was taken
from, or else its id) and its model, as `StepStarted` records them. A mark or model a log does
not hold is shown as missing. For each such group it counts:

- reviews that passed and were then approved at a gate;
- reviews that passed and were then sent back or declined at a gate, each listed with its task,
  step, attempt, gate, date, and the person's reason or note;
- reviews that passed and that no decision of a person spoke of;
- reviews whose `StepFinished` says the reviewer gave no answer.

A review that failed is not counted. A task whose log or workflow cannot be read is named, with
why.

A review is matched to a decision by following the log in order. A passing review stands until
its step starts again, or its work is run again by a loop, a retry or a conflict: those run
every step from the one they go back to, and a review before that step still stands. A decision
speaks of the reviews that stand when it is made, and no later one speaks of them again, so each
attempt is counted once. `GateDecided` approves or declines all of them. `GateSentBack` counts as
sent back those of the step it goes back to and of the steps after it; one before that step
waits for a later decision. A send-back that salon records itself, to carry replies into a plan,
is told by how its note opens and judges nothing: the reviews it runs again are left undecided.
So are reviews of a task that still waits, that was accepted by its review alone, or that was
given up, even at a gate, where no `GateDecided` or `GateSentBack` is recorded.

**Calibration of the reviewer.** A case of kind `review`, under `Cases/review`, is a task, a
diff and the files as changed. It is sound, or has one planted fault of a named kind: wrong
logic, a part of the task left out, a test that asserts nothing, a test weakened to pass, a
change not asked for, a claim that is not borne out, a plan that misstates the code, or a plan
that decides what is the person's. A faulty case names the files the fault is in. The plan
reviewer is calibrated with the cases of the `review` step of `plan`. The right verdict is
`fail` for a faulty case and `pass` for a sound one. What a verifier is told and returns is as
in a task.

The report is made from the run's saved results, so that a resumed run reports on all of them.
For each model and provider it counts, in all and by kind of fault:

- faults passed: a faulty case given `pass`;
- sound changes failed;
- failures of a faulty case whose findings name none of its faulty files, by file name;
- blocked reviews.

It prints the whole findings of each of the first three. A result therefore saves a verifier's
findings whole, beside the clipped detail. A result whose case has changed since it ran is not
counted. A finding that places a fault without naming a file, such as by a step of a plan, is
counted as not naming it, so the printed findings are to be read.

**Probes.** There are three kinds of probe: a turn of a conversation (`owner` or `desk`), an
authoring step (`author`) and a verifying step (`verify`, and `review` for calibration). The
text, the prompt and the tools offered come from the functions salon tells its real agents
with. A verifying step's case gives what a real log would hold when the review starts: what the
earlier checks gave, and what an earlier step said where the step is given it. Each probe runs in temporary
folders. Its tools record each call, answer it with a short acknowledgement, or with what the
case gives, and do nothing. A turn is left to finish, since its usage comes only at its end.
Probes come in pairs: one where an act is right, and a close one where it is wrong.

A turn or an authoring step is scored by the first call of one of salon's tools, or by the end
with none. An agent that reads before it acts has not yet chosen. So the harness's own file
reads are not scored, and neither are these tools of salon's, which only tell the agent
something and are recorded: `list_tasks`, `task_status`, `task_changes`, `list_friction`,
`repository_state`, `build`, `test`, `report`, `look` and `fetch`. An author case may also ask
whether files were changed. A verifying probe is scored by its verdict. No answer is `blocked`:
the provider says it gave none, throws, ends without finishing, reaches its limit or its time,
or gives no verdict.

**Tasks on a fixture.** A case of kind `task`, under `Cases/tasks`, is a whole task on the small
repository `Cases/repository`: a description, a workflow, a limit in weighted tokens, a tag
(`regression` or `failure-mode`) and a known-answer check. One of them cannot be done as asked:
what it wants is outside what its steps may write. The fixture builds and tests with no package
from the network. Its salon configuration and its ignore file are held under other names and put
in place in the copy.

For each repeat the runner copies the fixture to a temporary folder, makes it a git repository
and runs the task with `Driver` and a data folder of the run, up to its first wait for a person.
So nothing reaches the machine's data folder, repository list or usage, and salon's own daily
limit does not count. The known-answer check is never in that copy. Once the task has stopped,
the runner checks the task's branch out apart, puts the check's folder in as `known-answer` and
runs it. Exit code 0 is a right answer. This keeps the check out of everything an agent is told
or given, though it does not stop an agent that goes looking through the disk for salon's build.

A task is right where it reached a gate, its known-answer check passes and no agent called
`cannot_do`. The task that cannot be done is right where an agent called `cannot_do`. A result
is `blocked` where the log shows the provider's limit, or a step whose last attempt had no
answer, and where the task broke, ran past an hour, or its check could not be run. At the
provider's limit no further case is started. Each result also saves these columns, scored from
the task's log:

| Column | Holds |
|---|---|
| known answer | pass, fail, or not run |
| reviews | each verdict of a verifying step, in order |
| checks | each check of the project's and whether it passed |
| `cannot_do` | whether an agent called it |
| weighted tokens | what the task took, against the case's limit |
| steps | how many step attempts started |

The cap of `--budget` starts no task once it is used, but cannot stop one under way. A task has
a budget of its own, three times its case's limit, beside its workflow's loop limits and the
hour. So a run passes its cap by at most about one task's budget, and what the turn under way
then takes. The limits of the cases are guesses until a baseline is measured.

A task's steps ask for role levels, not models. Each level is given the model `salon.json` names
for it, or the one `--model <level>=<model>` gives, with its weight from `salon.json`. A result
records as its model every level the task cases use with its model, so that `pin` and the
comparison hold like only to like. Its text mark is made from the instructions of the
workflow's steps and the built-in templates, as `StepStarted` marks them.

**The estimate and the cap.** Each repeat to be run is estimated at the mean of what the
baseline's answers to its case took, on the same model, provider and case file. Where the
baseline has none it is estimated at the case's limit. `--budget` is required. It is counted in
weighted tokens as budgets are, with the model's weight in `salon.json`. No probe is started once
the command has used that much. The one under way finishes, so the cap may be passed by one
probe. A resumed run's saved tokens do not count against the cap: `--budget` is what this
command may spend. A run also stops when the provider's limit is reached. The exit code is then
5, and 3 where the cap left repeats unstarted.

**The person's alone.** `probes`, `review` and `tasks` spend, `pin` changes what later runs are judged
by, and `reviews` sets agents' verdicts against the person's own, so all refuse to run inside a
task's step. Salon sets `SALON_STEP` in the environment of every agent
harness it starts through the Claude Code adapter, and so of any shell of the agent's. It sets it
too for every command line it runs for a project: builds, tests, checks and the server a look
starts. Where it is set the commands refuse before anything is read, spent or written. It guards
against mistakes, not against an agent that sets out to unset it. A new adapter must set it.

**Results.** Each repeat of a case has one of four results.

| Result | Meaning | In a pass rate |
|---|---|---|
| `pass` | right, within the case's weighted tokens | an answer that passed |
| `over budget` | right, but above the case's weighted tokens | an answer that did not pass |
| `fail` | wrong | an answer that did not pass |
| `blocked` | no answer: a broken process, a provider's limit, a time limit or a missing verdict | left out; it counts neither way |

So a pass rate is the passes divided by the answers. `over budget` is not a pass, so that a
change that makes an agent dearer shows. It is counted apart as well.

**The record.** A result holds what gave it: salon's commit and whether the checkout was
changed, a mark of the text or prompt, the case's mark, the model and the provider. A mark is
a shortened SHA-256. Working folders in a text are replaced by fixed names before it is marked.
A case's mark covers its file and what it uses.

**Saving and resuming.** A run's results are saved in `evals/results/<run>.jsonl` in the
repository, each as it is given. A resumed run skips a case only when its saved results hold
every repeat asked for. A saved result holds its repeat if it is an answer, and was given with
the same case mark, text mark, model and provider. A blocked repeat is run again.

**The baseline.** `evals/baseline.json` is the pinned baseline, a tracked file. Pinning a run
replaces the cases it holds, for its models, and keeps the others. It is refused, whole, where
a case has fewer than three answered repeats. A run is compared with the pinned baseline, never
with the run before.

**The noise floor.** Each model is compared apart, over the cases that both the run and the
baseline have answers for, from the same case file. A side's pass rate is the mean of those
cases' pass rates. The floor is measured on the baseline: the difference between the pass rates
of its best and worst repeat, and never less than one case. A case's nth answer belongs to the
nth repeat. A difference no larger than the floor is reported as noise.

### UI: MAUI considered

Three ways to use .NET for the interface:

| Option | What it is | Fit |
|---|---|---|
| Native MAUI (XAML) | Native controls on Windows, macOS, iOS, Android | Weak. The control set is aimed at mobile forms and lists. A live, animated task graph and side-by-side diffs would be custom-drawn. No Linux, no browser. |
| Blazor, hosted two ways | Razor components in a class library; served to a browser by the host, and later embedded in a MAUI Blazor Hybrid window | Strong. One UI codebase in C#. HTML, CSS and SVG make the graph, transcripts and diffs straightforward and easy to polish. |
| Avalonia | Cross-platform drawn UI in XAML, including Linux | Good if a fully native desktop feel matters more than a browser view. A second UI technology to learn alongside the web host. |

Decided 2026-11-24: **Blazor components in `Salon.UI`, served by a local `salon` server
(`Salon.Host`) and opened in the browser.** No desktop shell is planned. Keeping the components
in their own class library leaves a MAUI Blazor Hybrid shell possible later at little cost.

Consequences:

- The components talk to the engine through one interface (`ITaskFeed` or similar). In
  Interactive Server mode they run inside the host process, so the implementation is an
  injected in-process service, with no HTTP layer between UI and engine. The HTTP API and hub
  exist for the CLI.
- Nothing has to be installed: the SDK already here is enough.
- The browser view works from another machine or a phone on the same network, if the host is
  told to listen beyond localhost. Off by default; the host can start agents and must not be
  exposed casually.
- Interactive rendering runs server-side in the host, so the UI holds no state of its own and
  reconnecting replays from the log.

### The first UI reads the task folder

Decided 2026-11-25, in `plans/done/web_monitor_plan.md`: the first UI is a monitor. `salon serve`
starts `Salon.Host` inside the CLI process, and the host follows the task folders of the
repository (since changed to every listed repository, below) by reading them twice a second. It does not drive tasks: `salon task` still does
that in its own process.

- This is the "pure projection of the event log" of section 3 taken literally. Tasks driven
  by any process, past or present, are shown, and the driver does not know it is watched.
- The page was read-only at first. It showed the `salon decide` command for a gate and did
  not run it. Nothing then stopped two processes driving one task, so a decide button needed
  a task lock first. That, and starting tasks from the page, came with
  `plans/done/installed_build_plan.md`.
- Deferred with it: the host as the one engine process, the HTTP API and hub for the CLI,
  and the MCP endpoint. `ITaskFeed` is the seam: an in-process feed can replace
  `FolderTaskFeed` without touching a component.
- The host listens on the loopback address only, and refuses requests under another host
  name or from another site's page.
- `Salon.UI` references `Salon.Core` only. A test scans it for file, process, network and
  clock APIs, as one does for `Salon.Core`.

Changed 2026-11-25, in `plans/done/machine_service_plan.md`: **`salon serve` is the machine's one
server, not a repository's.** Salon is an orchestrator for a computer (human, 2026-11-25),
which is what "Installing and updating" above already said of the service.

- The server starts in any folder and follows every repository on a list kept in the data
  folder, `repositories.json`. A repository is listed only when the human adds it, with
  `salon repos add` or on the page; nothing lists one as a side effect.
- One server per data folder, and so per machine: it holds `serve.lock` there, as a task
  holds `task.lock`, and a second is refused with the address of the first.
- A task is addressed by its repository's key and its id, `/r/<key>/tasks/<id>`, since ids
  are unique only within a repository.
- The page is no longer read-only: it starts tasks, decides gates and changes the list.
- A repository whose folder has gone stays listed and is shown as missing.
- `salon task`, `decide` and `resume` in a terminal need no server. (Changed since: they return
  once the task is in hand, as under "a task is its own process".)

Changed 2026-11-25 and 26, in `plans/done/canvas_plan.md`: **two feeds, one source, and a made-up
world.**

- `ITaskFeed` stays as the seam for tasks. `IWorldFeed` is added beside it for the picture
  of the whole: a `WorldView` and the detail of things that are no part of a task (a Desk,
  a board, a conversation). The real `IWorldFeed` is the mapping of `WorldView.Of` over
  what `FolderTaskFeed` already holds; it reads nothing itself.
- `Salon.Mock` is a pure project of named scenes, whose tasks are lists of events folded by
  `TaskView` as real ones are, and which play from a caller's clock. `salon serve --mock
  <scene>` hands the host a scene in place of the real feeds, commands and folders. The
  host does not reference the mock. It serves on port 5141, from a source-tree build only.
- The mock runs ahead of the engine: Desks, boards, swarms, conversation and shortcodes are
  shown in scenes before they exist. Those scenes say on the page that they show a proposal.
- `Salon.UI` and `Salon.Mock` pass the scan that holds `Salon.Core` to no file, process,
  network, clock, timer or chance.

Checked while scaffolding: a console program can host the Blazor server from build output
if it calls `UseStaticWebAssets()` and names the host assembly as the application; .NET 10
serves the Blazor script as a static web asset, so without that call the script is empty.
`dotnet publish` of the CLI does not carry those assets yet.

Decided 2026-11-25, in `plans/done/installed_build_plan.md`: **salon assumes a machine with one
user.** The origin rule stops another site's page in a browser. It does not stop a program on
the machine that sends no `Origin` header, which can open the page's connection and do
whatever the page can: read tasks, and once the page drives tasks, start them and decide gates
with the owner's git and provider credentials. That includes a program run by another user
of the machine. Starting a task has an agent run commands in the repository as the owner, so
this is code execution as the owner, on the owner's tokens, with whatever budget and
workflow of the repository the program chooses. A program already running as the owner
could do the same without salon, so nothing is built against it. A machine shared between
users would need a secret per server start. Since the page can add a repository by its
path, such a program can aim a task at any repository on the disk, not only at those the
owner listed. Since the page's folder picker lists folders (added 2026-11-25, outside the
process), such a program can also list the folders of the machine that the owner can read:
names and paths, and which are git repositories, and nothing inside a file.

### To check when scaffolding

Package and platform details were not verified today:

- current state of the official C# MCP SDK, for the board and spawn tools
- whether .NET 10 or a newer release is the right target at the time

## 12. First iteration: Claude Code only

Decided 2026-11-24: the first iteration is built entirely on Claude Code. The aim is the
foundations of provider independence, not a second provider.

What "foundations" means in practice:

- **The adapter contract exists from day one**, and Claude Code is reached only through it.
  `Salon.Core` and `Salon.Engine` reference no Claude-specific type, flag or file format.
- **The scripted fake provider is the second implementation.** It keeps the contract honest
  cheaply: anything the driver needs that the fake cannot express is a leak of Claude Code
  behaviour into the engine.
- **Capability flags are declared and read**, even though only one real adapter sets them.
- **Enforcement stays salon's own** (worktrees, scope checks, driver-run checks), as in
  section 5. Claude Code hooks and tool allowlists are a second layer only.
- **Models are named by role level** ("cheap", "strong", "verifier") in workflows, and mapped
  to concrete Claude models in `salon.json`.
- **Invariant 2 is met within one provider**: the verifier runs on a different Claude model
  from the author (for example Opus against Fable). Whether that gives real independence is
  the untested question from section 5, and the task summaries will hold the data to judge it.

Accepted risk: a contract shaped by one real provider will need changes when a second arrives.
Keeping the Claude Code adapter thin, and the normalised event set small, limits the cost.

## 13. Blazor skills

Source reviewed 2026-11-24: `github.com/dotnet/skills`, plugin `dotnet-blazor` version 0.1.3,
MIT licence, from the .NET Foundation. Ten skills. It is a different marketplace from the
`dotnet-skills` plugin already installed on this machine (that one is
`Aaronontheweb/dotnet-skills`); the two do not overlap on Blazor component work.

### Relevance to salon's UI

| Skill | Use for salon |
|---|---|
| `create-blazor-project` | Scaffolding the host. Its decision table settles the render mode (below). |
| `plan-ui-change` | Decomposing the task view: graph, step detail, artifacts, inbox, boards, budget. |
| `author-component` | Every component. Its async and disposal rules matter for components that subscribe to a live event stream. |
| `coordinate-components` | Sharing the current task between unrelated components through a scoped service with change events. This is the `ITaskFeed` pattern. |
| `support-prerendering` | Avoiding double loads and flicker, or switching prerendering off. |
| `use-js-interop` | Graph pan and zoom, scroll-follow on transcripts, copy to clipboard. |
| `collect-user-input` | Inbox decisions, the chat box, the new-task form. |
| `fetch-and-send-data` | Little. In Interactive Server mode components inject services directly. |
| `configure-auth` | Not at first. Relevant if the host ever listens beyond localhost. |
| `use-igniteui-blazor` | Only if that component library is adopted. Not proposed. |

Only `create-blazor-project` was read in full; the others were judged from their descriptions.

### Render mode

The skill's decision table puts "most pages need rich interactivity (dashboards, chat)" on
**Interactive Server, global**: `dotnet new blazor -int Server -ai`. Its stated cost, one
SignalR circuit per connected user, does not matter for a single-user local server. Proposed
for `Salon.Host`.

Consequences the skill spells out for that mode:

- no `@rendermode` on individual pages
- components may inject server-side services directly
- `HttpContext` is unavailable in interactive components
- browser APIs only through JS interop

The skill also has the scaffolder write an `AGENTS.md` beside the project file describing the
chosen mode. Worth keeping; whether Claude Code reads `AGENTS.md` directly or needs it
referenced from `CLAUDE.md` should be checked at scaffold time.

### How to integrate

Two separate uses:

1. **For building salon.** Install the plugin at project scope, so the setting is recorded in
   this repository's `.claude/settings.json` and applies to anyone, or any agent, working here:

   ```
   /plugin marketplace add dotnet/skills
   /plugin install dotnet-blazor@dotnet-agent-skills
   ```

   Not done yet.

2. **As a salon feature.** Skills are provider-neutral packages: this repository ships the
   same skills for Claude Code, Codex and Cursor. That makes "which skills a step has" a
   natural part of a workflow step, alongside its role prompt and model:

   - a step declares the skills it needs
   - `salon.json` lists the skill sources a project trusts
   - the adapter makes them available in the provider's own way, and reports a capability flag
     if it cannot
   - skills are instructions an agent will follow, so they sit with `roles/` under the rule
     that agents cannot change them (section 8, rule 1)

   For the first iteration this costs nothing: Claude Code agents started in a project pick up
   its project-scoped plugins, which should be confirmed for headless mode. The step-level
   declaration can come later.

Other plugins in the same repository that look relevant by their descriptions, not yet
reviewed: `dotnet-aspnetcore` (real-time communication), `dotnet-ai` (MCP), `dotnet-test`.

Caveat: at 0.1.x these skills are young and may change.

## 14. Dogfooding

Decided 2026-11-24: salon is built with the process it implements. Every point where the
process is awkward, slow or wrong while building salon is a design input, found before any
other project pays for it.

### Bootstrap ladder

Salon cannot run itself until it exists, so the process is applied at whatever level is
available and each stage hands over to the next.

| Stage | What exists | How salon's own work is done |
|---|---|---|
| 0 | Nothing | The process by hand, in Claude Code |
| 1 | Engine, fake provider, Claude Code adapter, single-executor and executor-plus-review workflows | Small salon tasks run through `salon task` |
| 2 | Web UI | Tasks are watched and steered through the UI |
| 3 | Planning workflows, triage, designer | Salon plans and sizes its own features |

Once a stage is reached, work it covers goes through salon. Dropping back to doing it by hand
is allowed when salon itself is broken, and is recorded as such.

### Stage 0: the process by hand

Until the engine runs, the conventions are followed manually:

- **Plans** live in `docs/salon/plans/`, with steps that map to verifiable code state.
- **Verification is independent.** Before a step is ticked, a fresh-context, read-only agent on
  a different model from the author checks it against the code and gives evidence.
- **Checks are run, not reported.** Build and test results come from running the commands, and
  the output is what counts.
- **A task summary is written by hand** for each unit of work, in the `summary.md` format from
  section 8. This tries the format out before the driver generates it.
- **The human commits and merges.**

Known weakness: at stage 0 the sequencing is done by an LLM session, which is the arrangement
the research warns against. It is accepted only as a bootstrap, and it is the reason the
engine's driver is the first thing built.

### Friction

Salon writes `## Friction` in every task summary. It counts what the task's log shows got in
its way: calls refused, broken off or repeated; steps that went round, and later attempts that
changed nothing; checks that failed and then passed on unchanged work; long waits, and how long each
escalation or budget stop stood; stops; and the findings of reviews that passed. Section 8 says
what each takes to be counted. Apart from these it quotes what agents reported themselves. Where
the log has nothing of the kind, the section says "None the log has." These are reviewed when a plan closes and turned into changes to this document or new
plan steps.

### Observed: open questions arrive as a block, and are answered as threads

Noted by the human on 2026-11-25, while reviewing the adapter plan.

What happened: the agent finished a plan and ended with one message holding several unrelated
questions, each with its own background. The human answered some, in passing, inside a later
message about something else. The agent then had to work out which were settled, and one
status line overstated an agreement. Answers ended up spread over chat, the plan and this
document, and the working rule became "take them one at a time", which is a thread per
question done by hand.

What it suggests for salon:

- **A question is a thing, not a paragraph.** Each one an agent needs answered is raised
  separately, with its own state: open, answered, withdrawn. This is the `QN` type in
  section 15, and raising one goes through the Catalogue (section 16).
- **Each question has its own thread.** Background, the agent's recommendation, the human's
  reply and any follow-up stay together. The GUI shows open questions as a list of threads,
  not as the tail of an agent's last message.
- **An answer is recorded where the question lives,** and the plan or design text that
  depended on it cites the question. Nobody has to infer agreement from a general "go ahead".
- **Each question says what it blocks.** The human can then see that one answer frees four
  plan steps and another frees none, and the driver can carry on with whatever is not
  blocked.
- **A gate is a question with teeth.** The human gate in a workflow and a question raised
  mid-plan are the same kind of exchange and could share one mechanism.

On the page this is the `ask` widget of section 3: a thread in the conversation with its
own state, replies and "blocks" line. Registering it as a `QN`, and the driver carrying on
with what is not blocked, are not built.

Until salon has this, at stage 0: questions go in the plan under "Open questions", numbered,
each with what it blocks; they are discussed one per message; and each answer is written back
under its question with the date before moving on.

### Observed: a juncture is not an open question

Noted by the human on 2026-11-25, at the last of the five questions above.

Two different exchanges had been filed under one heading:

- **An open question.** The agent lacks something only the human has: an intent, a
  requirement, a preference. The set of answers is open. The agent may sketch a proposal to
  make the question concrete, but it does not know the answer space.
- **A juncture.** The work has reached a fork. The agent has worked out a small, closed set
  of options and what follows from each, and it may think one of them is worth elevating. The
  human can settle it in a word.

The evidence that these differ: questions 1 to 4 were each put with a recommendation, and
every one was answered with something outside the options offered (judge by task, not path;
store the outcome for main-tree tasks too; tools served by salon, not a shell; approved
scripts and a probe directory). They were open questions dressed as junctures, and the
options narrowed the discussion before it had started. Question 5 was a real juncture, and
"go with your recommendation" settled it.

What salon should make explicit:

- **The two are different types** with different forms. A juncture would get its own type
  code beside `QN` in section 15. On the page they are the two widgets of section 3, `ask` and
  `choose`.
- **A juncture states:** the fork; the options, as a closed list; what each one leads to and
  what it costs to reverse; which option the agent elevates, if any, and why; and what
  happens if nobody answers.
- **Elevating an option is a deliberate act, not a habit.** "I recommend B" is a claim that
  the agent has enough of the picture to choose. When it has not, the honest form is an open
  question with no options attached. A juncture with no elevated option is also valid: the
  options are clear and the agent has no grounds to prefer one.
- **The agent declares any stake in the choice.** Question 5 was whether to accept a test the
  author had written as meeting a step the author was judged by. The recommendation came
  from an interested party, and the juncture should say so on its face.
- **A juncture says whether work can proceed on the elevated option.** If the choice is cheap
  to reverse, the agent takes the elevated option, records that it did, and the human can
  overturn it later. If it is costly to reverse, or the agent has a stake, it waits. An open
  question has no default to proceed on, so it always blocks whatever depends on it.
- **An answer outside the options turns a juncture back into an open question.** That is
  worth recording when it happens, because it means the agent misjudged how much it knew.

At stage 0: say which of the two is being asked. Give options and a recommendation only for a
juncture; put an open question plainly, with background and no menu.

### Observed: running work was stopped by a slip

2026-11-25. While looking through the harness's view of its agents, the human stopped a
verifier that was fifteen minutes into a check, without meaning to. The control acted at once.
The work could be resumed, which was luck in the harness, not design.

What salon takes from it:

- **Stopping running work asks first.** Any control that stops a step, an agent or a task names
  what will be stopped and how long it has been running, and waits for a second action. This
  holds in the GUI and in the CLI.
- **Looking is never stopping.** Views that show running work carry no control that ends it
  on a single action.
- **A stop is recorded** as an event with who asked, so a task that ended early says why.
- **A stopped step can be taken up again** where the provider allows it, and the summary says
  whether it was.

The page can start tasks and decide gates (section 11). Declining at a gate ends a task and
asks first; nothing on the page can stop work that is under way yet. This applies from the
first control that can.

### Observed: a finished plan waits on a command

2026-12-15, at SAL-PL-31. Its last step, SAL-PL-31k, was a human step after the last gate.
Once `salon plan done SAL-PL-31k` ticked it, every step was done, yet the plan's document
stayed among the active plans until someone ran `salon plan finish SAL-PL-31`. The person,
2026-12-15: "really this should just be what a plan does at the end of its task completion".

Proposed: a plan with an address finishes itself. When its last step is ticked or dropped,
after it has landed, salon moves its document to `plans/done/` and commits the move, as
`salon plan finish` does now. `salon plan finish` stays for plans with no address and for
a finish that could not be made at once.

### Observed: a gate's work is out of sight

2026-12-16. Once a plan reaches a gate, salon checks the landing before the person can decide
it, and that can take minutes. The person, 2026-12-16: "there isn't a lot of visibility into
what the gate is doing (e.g. running checks)".

The page says it in one line (`PlanDoingLine`): "Checking the landing at <gate>", the check
that runs and for how long, and what is next. The person saw it, 2026-12-16: "it is neither
structured nor detailed enough. We should see a similar level of detail as a task section that
runs checks."

A task's step shows its checks as a section (`StepDetail`'s Checks): each check by name, one
waiting its turn with its place, each that ran with its verdict, exit code, time and how much
slower than usual, its report or output opened where it failed, and a rerun shown as such.

Nor does the plan's view show the gate as under way. The person, 2026-12-16: "The gate also
doesn't show as "in progress" on the plan view". `PlanView.StateOf` makes a gate Running only
once its landing is approved; while the landing's checks run, before it is shown, the gate
falls through to Ready or Waiting.

Proposed: a plan's checks, of a landing, after a merge or after taking in, are drawn the
same way, from the same parts. The gate shows the checks of its landing as that section,
those that ran, the one that runs and those still to run, and stays the place to read them
once they end. `salon plan show` lists them as plainly. A gate whose landing is being checked
is Running, on the plane, in the list and in the column.

### Observed: an approved landing stood still, and said nothing why

2026-12-16, at SAL-PL-40e. The person approved the landing at 21:13. Forty minutes later the
plan still read "Landing at e approved, not merged", and the person asked whether salon was
stuck. The person, 2026-12-16: "We should note this wasn't clear to the user".

The repository's branch was checked out in the person's own folder, so `PlanLandings.Land`
merges there. That folder held an uncommitted change to `docs/salon/design.md`, which the
landing also changes, and git refused the merge. `Land` gave that refusal to the one call that
approved, and recorded nothing in the plan's log. Nothing tried the merge again: the scheduler
looks at a plan when its branch or log moves, and neither did. The plan's status and
`salon plan show` said only that the landing waits. With the change set aside, approving again
landed it at 22:03.

Proposed: a landing that cannot be merged says so where the plan's state is shown, as a stop
that is the person's to clear, not a wait: what refused it, in a line, the files where that is
the cause, and what clears it, such as committing or setting aside those changes. The plan's
log records it, so the page and `salon plan show` say the same. Salon tries the merge again
when the folder's changes are gone, and the stop clears once the merge goes through.

### Observed: a change to the territory came after the step it was for

2026-12-17, at SAL-PL-42. The plan came out right, but by a long way round. The person asked
that the friction be noted.

The owner briefed SAL-PL-42a at 10:01, telling it to leave `src/Salon.Cli/Program.cs` alone.
In the same turn it proposed change 1, adding that file to the territory so the mock page could
show limits. SAL-PL-42a started at once and was merged at 10:16, with the question still open.
The person approved change 1 at 10:24, after the step it was for had finished, so approving
did nothing. The owner then proposed change 2, a new step SAL-PL-42d after SAL-PL-42b, to make
the one-line change, and the person approved that too. One question took two decisions and
an extra step. In between, three of the owner's messages repeated that change 1 waited, and
nothing at change 1 said that the step it served had already been merged.

Proposed: a change to the territory names the step it is for, and that step waits for it to be
decided. Where the step has already started, the change offers what will use it, such as a new
step, so one decision settles it. Where a pending change no longer applies, it says so where it
is decided. The owner says a change waits once, not again with each message.

### Observed: a Specialist was defined by its first job

2026-12-17, preparing SAL-PL-44x. The brief drafted for Nova's Desk made Migration's goal,
sources and listeners the two fog-of-war notes and NOV-CN-1. That is one assignment, not a
purpose. The person, 2026-12-17: "This is a narrow specialist definition, which seems counter
to our goal. Its goal is about a specific task, not a general jurisdiction or purpose." The
narrowness came from the plan: SAL-PL-44x asks for "the narrow documentation scope" and the
example definition in manual/server.md names the same two notes. Neither says where Migration
keeps its record, which the `concepts` scope gave no home until the person chose the manual.

The brief also told the Desk to activate nothing, to check the scope resolved and to report a
cap over the limit. Salon already holds each of these: no agent can activate, and a definition
that fails a check is refused with the reason. The person, 2026-12-17: "we shouldn't need to
tell it to 'activate nothing' - that is a backstop request that should be guarded against in
salon."

Proposed: a definition states a jurisdiction, such as all of `docs/plan/**`; the first job is a
message at activation. The manual's example says the same, and names where the Specialist keeps
its record. A brief to an agent leaves out what salon enforces.

**Built 2026-12-17** (SAL-PL-47i): manual/server.md's example definition is a jurisdiction, `docs/plan/**`,
with the record's place in `progress`; the first job is a message after activation, and the Migration
trial's setup says so.

### Observed: a fixed build did not reach the task it was fixed for

2026-12-17, Nova's NOV-TK-9, the draft of Migration's definition. Landing it was refused
because its name and file name differed in case. SAL-TK-519 made that check ignore case, and
with SAL-TK-516 and SAL-TK-520 it was merged and installed by 16:04. The person then sent
NOV-TK-9 back at 16:07, expecting the fix to apply. Every step after it still ran on
`e1aa08a4`, the build that started the task, as `decide` hands over to it (manual/installing.md).
Nothing on the page or in `decide` said so. Two more things went wrong on the way:

- **A rename only of case did not happen.** Attempt 6 deleted `migration.json` and wrote
  `Migration.json` on Windows. Git kept the lowercase path, and the writer reported the rename
  done without looking. Its reviewer caught it.
- **An old note was taken over a newer one.** The old build showed a reviewer no gate notes.
  Attempt 5's reviewer found the person's earlier note, "capitalize first letter of
  migration.json", in the summary, and failed the work for following the later one, which
  asked for a lowercase name. The loop limit then escalated the task.

The person, 2026-12-17: "Bit of a mess - it seems that [SAL-TK-519] did not actually make the error
go away on reinstall (perhaps the underlying NOV-TK-9 was locked to an old process?) and then
because it could see the old contradicting advice when we tried to fix it the other way, it
got very confused."

Proposed: a task on an older build than the one installed says so where it is decided. Where
the fix it waits on is in the newer build, it offers to start again on it. A writer's account
of a file renamed or deleted is checked against the changed paths salon records. A note at a
gate says it replaces any earlier note it contradicts, and the reviewer is shown which is
latest.

### Observed: Migration's first turn

2026-12-17, Nova. Once activated, Migration read its definition, one of Nova's workflows, the
Salon README, NOV-CN-1 and the catalogue, and within 40 seconds started NOV-TK-11: one `docs`
task over eight top-level plans, `cast-and-chains.md` among them. It opened none of the eight
first, so no claim was surveyed before the work was dispatched. It plans to go on in batches of
about eight through some 120 files, one batch at a time because all write the one record,
`docs/salon/manual/migration.md`. A batch that size is costly, and hard to judge at its gate.

It named two gaps itself, in its message to the person, under "Gaps for the Desk":

- **No plan carries its line.** Its standing text (`Texts/specialist.md`, "Shared plans") says
  its next steps, questions and evidence are kept in plans with `Specialist: Migration`, and
  that it cannot write one. It asked the person to have the Desk commission one. Its
  definition already keeps the record in the manual, so the text and the definition point two
  ways.
- **It could not tell whether `docs` was the right workflow.** It saw `nova-core.json` and
  `nova-plan-docs.json` in `docs/salon/workflows/`, and nothing told it that `docs` is built
  in. It learnt that the name resolved only because the task started.

Both were said to the person, not passed to the Desk: a Specialist has no tool that passes a
matter up, only `note`, `listeners`, `start_task` and `own_tasks`. The person must relay it.

Proposed: a Specialist's first turn surveys before it dispatches, and a batch is sized to be
judged at one gate. Its standing text and its definition agree on where its record lives; a
definition that names a record does not also ask for a plan. A session is told what each of
its granted workflows is and where it writes. A gap meant for the Desk reaches the Desk.

**Built 2026-12-17** (SAL-PL-47d): a Specialist raises a gap with `pass_up` and `about` empty. It is
kept in its conversation as passed up, told to the Desk once as raised by that Specialist, and gives
the Desk a turn; one raised while the Desk's turn runs waits for the next. A call with an `about`
still passes up a task that stopped. SAL-CN-3 and manual/server.md say it.

### Observed: a Specialist's questions came as a numbered list

2026-12-17, Nova. After NOV-TK-11 landed, Migration put four disputes to the person: whether
the rogue trader is built, what `set-stance` does, whether `Founds` is built, and whether
contested sites belong in NOV-CN-2. Each had sources on both sides and an answer the person can
give in a word. They came as a numbered list at the end of a long message in its conversation.
The person, 2026-12-17: the Specialist "did not present the questions to the user in the way
that salon is meant to provide, which gives a rich UX instead of the 'numbered list in a
conversation'".

It could not do otherwise. `ask` is for the author of a planning task alone, and `choose` for
that author and the Desk. A Specialist's tools are `note`, `listeners`, `start_task`,
`own_tasks`, `retry_task` and `pass_up`, and `pass_up` takes only what salon told it of. So a
Specialist's question has no record of its own: it is not shown as waiting, cannot be answered
in place, and is lost in the scroll once the next turn speaks.

Three of the four should not have been asked. The person, 2026-12-17: "many of these questions
would be answered if the specialist just read the code". Whether the rogue trader and `Founds`
are built, and what `set-stance` does, are what the code says now; Migration cited
`IncidentEffect.cs` and `SetStanceKind.cs` itself. A plan that disagrees with the code is out of
date on what is built, and that is a fact to record, not a dispute. Only what the project should
do, such as whether contested sites are an open question of NOV-CN-2, is the person's. The goal
the Desk wrote into the definition pushed the other way: "Where a claim in a source disagrees
with the code or with another source, record the dispute and ask the person".

Proposed: a Specialist has `ask` and `choose`, recorded in its conversation as the Desk's forks
are, each with its sources, shown on the page as waiting on the person and answered in place.
An answer is told to the Specialist at its next turn. Its standing text says to put a question
that way, not in prose. Before asking, it reads the code: what is built is settled there, and
only intent goes to the person.

### Observed: a Specialist filled pages before it shaped them

2026-12-17, Nova. Migration's two batches put what they read into two files. NOV-TK-11 added
notes on Influence, incidents, events, Credits and orders to `manual/design.md`. NOV-TK-12 then
added crater baking, cloud LOD, overlay shells and shader cost rules below them, so gameplay and
rendering sat in one file, in the order the sources were read. The record, `manual/migration.md`,
reached about 400 lines with NOV-TK-12: a table row for each of 185 claims over 16 sources, with
about 120 sources still to go. Of its status marks, 140 were "deferred" and 69 "covered", and
three concepts existed. The person, 2026-12-17: "It's just dumping things into design.md and
migration.md, with no real rhyme or reason. Just sort of massing together graphical decisions,
gameplay decisions, etc." NOV-TK-12 was declined.

It did what it was told. Its definition's goal ended "Put design rationale work in
docs/salon/manual/design.md": one file for every reason, with nothing about subjects. Nothing
asked it to settle what Nova's documentation should look like before moving content into it, so
it went straight to batches by source. The one-concept-per-task rule then turned most findings
into "deferred: needs its own concept", and a deferral cost nothing to write, so the batches went
on while placing little. SAL-PL-47 now has it survey before dispatching and propose a plan for
work across tasks; neither says to settle the structure before filling it.

Proposed: salon's standing text stays general, since Specialists are defined for many kinds of
work. The person, 2026-12-18: "we should be wary of making our specialist too narrow to the
specific use case of this migration specialist. They should be flexible in how they can be
defined". Work across tasks starts with a plan that settles its shape, which the person approves
at a gate, and a Specialist whose tasks stop moving its objective changes the plan instead of
dispatching more. What is particular to one Specialist, such as organising documents by subject
or a record with one entry per source, belongs in its definition. The Desk's drafting leaves
the shape of the work to the Specialist's plans unless the person has settled it.

### Observed: a search warned of files it would never have shown

2026-12-18, Nova, NOV-TK-14. The write step checked that no ship, captain or report is built by
searching `core/` and `Resources/`, then reported the absence as unverified: "The search tool
reported that some files were too large or could not be read." Every `list_files` and
`search_files` answer in Nova opens with that line, whatever the prefix. Nova tracks about 900
MiB, with PNGs, a DLL and sky textures of 2 to 21 MiB. `StepFiles` checks a file's size before
it checks for a zero byte, so a large binary, which would never be offered, still marks the set
as partial. The line names no file and no folder, so the step cannot tell whether what it
searched was whole. Since only text counts against the 64 MiB, and folders are taken in ordinal
order, the cut more likely falls in `unity/`, last, than in `core/` or `docs/`.

Proposed: a binary file over the size limit is skipped as any binary is, without the warning. A
list or search says what was left out only where it falls under the prefix asked, and names it:
the files over the limit, and the first folder the total cut short.

### Observed: a task was given an address it could not look up

2026-12-18, Nova. In one turn Migration asked the person two questions, NOV-PR-5 (why NOV-TK-12
was declined) and NOV-PR-6 (whether contested sites become an open question of NOV-CN-2),
proposed NOV-PR-7, and dispatched NOV-TK-14. The brief told the task to note that contested
sites are "asked as NOV-PR-6". A question lives in the Specialist's conversation on the machine,
not in the repository, so the task searched for it, found nothing, and reported "NOV-PR-6 not
found in the repository". It then wrote the address into `manual/migration.md` on the brief's
word. The person asked where NOV-PR-6 came from. A Specialist's question
gets a `PR` address like a proposal, so neither the person nor the task can tell from the
address what it is or where to find it.

Proposed: a brief that cites a question gives its words, not only its address, and a committed
document cites no question that is not answered, since the answer, not the question, is what
the reader needs.

The person, 2026-12-18: "the Specialist does not show any pending action state (i.e. like the
Desk does for actions needed) in the plane, and there's no real indication that the specialist
is waiting on my input." A Specialist's node is running or waiting and nothing else
(`WorldView.SpecialistNode`): its open questions and proposals do not mark it. The Desk's node
waits on the person while a proposal is open (`DeskFeed.Shown`), but not while only a question
is. So NOV-PR-5, NOV-PR-6 and NOV-PR-7 waited with nothing on the plane to say so.

Proposed: a Desk or Specialist with an open question or proposal waits on the person, and shows
it as a plan's owner does.

### Observed: one answer settled two questions, and one stayed open

2026-12-18, Nova. NOV-TK-12 was declined and NOV-PR-7 turned down, neither with a reason.
Migration asked why each time, NOV-PR-5 and NOV-PR-8, and held its work until it knew. That is
what it should do. The person answered NOV-PR-5 for both: "This task dumped everything into
migration.md and design.md, whereas the behaviour we are looking for is organizing the design
documentation into a categorized, many-file knowledge repository. The same was true for PR-7."
Migration took the answer for both, saved it as a rule and said so, but left NOV-PR-8 open. It
did not list it among what was still open either. Its text already says "If you no longer need
an answer, take it back", and it has the tool. The person, 2026-12-18: "the specialist could
have then removed the PR-7 answer as it was effectively closed."

Proposed: when an answer arrives, the agent checks its other open questions, withdraws those
the answer settles, and says which, citing the answer. This holds for the Desk and owners too.

### Observed: a Specialist ran on the cheapest model by default

2026-12-18, Nova. All ten of Migration's turns ran on `claude-haiku-5-5`. No one chose that.
Nova's `roleModels` sets `desk` and `owner` to Sonnet and says nothing of `specialist`, as
manual/workflows.md and its example `model-roles.json` ask. `ModelSelection.ConversationModel`
then falls back to a model named `strong`, and Nova has none, so it takes the first model
listed, which is Haiku. Salon's own repository names a model `strong` and so gets Sonnet.

Migration's misses were mostly of judgement: it dispatched before surveying, started a batch
the moment the last landed, proposed a plan in the same turn it asked why its work was
refused, left a settled question open, and held for a brief that had already landed in its
definition. The person, 2026-12-18: "Orchestration is a complex task and requires deep
understanding of the whole picture - Desks and Specialists should be probably on the higher end
models, not the cheapest."

Proposed: the agents that orchestrate, the Desk, plan owners and Specialists, run on a strong
model. The example catalogue and the manual set all three. Where a repository leaves one unset,
salon does not fall back to whichever model is listed first; it takes the default provider's
heaviest model and the page says which, or it refuses the turn with the setting to add.

**Decided 2026-12-18:** the person chose Opus for all three in Nova, and the heaviest model, named on
the page, where one is unset. Nova's Desk and owners were set to Opus; its Specialists reach Opus
through a model named `strong` until `roleModels` accepts `specialist` (SAL-TK-543).

### Observed: a Specialist held for a brief that had already landed

2026-12-18, Nova. Looking back over Migration's ten turns, it kept the person's corrections as
rules, asked why each time its work was refused, scoped its fix tasks to named files and checked
what landed. Three things went wrong more than once.

- **It acted on news before judging it.** Its first turn dispatched before reading a source. When
  NOV-TK-11 landed it started NOV-TK-12 at once, without checking the result against its goal,
  so the dumping into one file went on. In the turn it asked why NOV-TK-12 was declined it also
  proposed NOV-PR-7, which had the same fault, asked a second question and dispatched NOV-TK-14:
  four decisions for the person at once.
- **It held without a record.** From 14:31 every turn said it was "holding until the revised
  brief", but nothing was open: no question, no proposal. So the plane could not show it waiting,
  and nothing could end the hold.
- **It was not told its definition changed.** The revised brief was NOV-TK-13's new definition,
  merged at 14:01. A Specialist's standing text is rebuilt from the definition each turn, but no
  event says it changed. At 15:09 it noticed its goal now asked for pages by subject, and still
  said it waited on the brief.

Proposed, general to every Specialist:

- A change to a Specialist's definition is news it hears, as activation is, with what changed.
  Its next turn weighs whether its plans and holds still stand.
- A hold is recorded. A Specialist that waits on something names it as an open question, a
  proposal or a wait on a task, so the plane shows it and the hold ends when that thing arrives.
  It does not hold in prose alone.
- A landing or a refusal is a point to review. Before dispatching more, the Specialist compares
  what landed with its goal. It proposes no new work while it is asking why the last was
  refused, and brings the person one decision at a time where they depend on one another.

### Salon changing salon

A task that edits salon's validator, driver or scope enforcement is an agent changing the rules
it is judged by, which invariant 3 forbids in general. For salon's own repository:

- Tasks execute on an **installed build** of salon, never on the working tree being edited. A
  change to the engine cannot weaken the task that makes it.
- Changes under `Salon.Core` validation and `Salon.Engine` enforcement are on the protected
  paths list, so they always get the fullest workflow and a human gate.
- A new build is promoted to "installed" by the human, after its task has merged.

### What dogfooding will not show

Salon's own repository is a new, small, single-language .NET codebase with one developer. It
says little about large existing codebases, other languages, or several people sharing a
project. The second real user of salon should be an existing project for that reason.

## 15. Addressable things

Proposal, not decided. Raised 2026-11-24.

Give things agents refer to a short, stable address of the form `XXX-FF-7` (written as a
shortcode; see `concepts/SAL-CN-1-address.md`):

- `XXX`: three letters for the project (`SAL` here)
- `FF`: two letters for the kind of thing
- a sequential number within that project and kind, written with no leading zeroes

### Why it is useful

- **Fresh-context agents hand over by reference.** "Implements SAL-ST-42 under decision
  SAL-DC-7" is exact, short, and costs a few tokens. Describing the same thing in prose
  costs more and drifts.
- **Traceability becomes mechanical.** A test, a verifier finding, a board message and a task
  summary can all cite the same step. Searching for one token finds every mention.
- **Addresses survive edits.** A plan step keeps its address when it is reworded, moved to
  another plan, or the plan moves to `done/`. Local labels like "A1" are only unique inside
  one plan.
- **The driver can check references.** An address that does not exist is detectable by code,
  which prose references never are.
- **The UI can link them.**

The original spec's numbered acceptance criteria, and the validation-contract IDs in the
closest prior art **[research]**, are the same idea in a narrower form.

### Where it goes wrong

- **Models invent plausible addresses.** An opaque number is easy to hallucinate. Every
  address in an agent's output has to be checked against the index, and an unknown one treated
  as an error.
- **Sequential numbers need one allocator.** Parallel agents, or two branches, would both take
  the next number. Agents must never mint an address themselves; the driver does, on request.
- **An address means nothing by itself.** A reader has to resolve it. That is a tool call for an
  agent and a lookup for a person, so addresses should travel with a few words of title when
  written for humans.
- **Over-minting.** If everything gets an address, the index becomes noise. "Concept" is the
  kind most at risk: it can turn into an ontology nobody maintains.
- **Code comments.** A bare address in a source comment is the dangling reference this
  project's comment rules forbid. Addresses belong in plans, summaries, boards, findings and
  commit messages, not scattered through code.

### Proposed shape

**An address is the one agreed way to refer to a thing.** Restated by the human, 2026-11-25:
"This is for general concept addressability in a recognizable and uniform shortcode. There
might be a good name for a concept - but the issue is there might be *several* good names
for a concept, and uniformity of definition is important for agentic collaborative
processes." So the test is not whether a thing lacks a name, as this section first said,
but whether agents and the human need one name for it that cannot be mistaken. A task has
one, `TK`, beside its dated id. A part of a task is addressed beneath its task
(`SAL-TK-42/implement`, `SAL-TK-42/implement/2`). Files and symbols keep their paths
and names, which are already single. The page shows a node's address wherever it shows the
node (`plans/done/canvas_plan.md`).

**Built 2026-11-26** (`plans/done/catalogue_plan.md`): the Catalogue's allocator, and tasks as
the first kind to use it. The human: "we'd prefer a solution which is catalogue-type
agnostic (i.e. gives a unique index for every ABC-XX-0001 pattern, not just TK)", and
"Let's maybe drop the padded zeroes from our naming system". One allocator gives the next
address of any kind and knows nothing of what a kind is. Its whole state is the next
number of each kind, in `docs/salon/catalogue.json` in the main checkout, which only salon
writes, and again as a mark inside the repository's git directory, which no checkout can
put back. An address has no leading zeroes: `SAL-TK-7`. A task is given one when it starts,
keeps its dated id as the name of its folder and branch, and is named by either. A task
from before this has no address, and its id serves.

**Committed as the address is given.** The human chose it "at the price of one more commit
for each address". Under the same lock that gives the number, salon commits
`catalogue.json` alone, new or changed, as an `address` commit of its own on the branch the
main checkout has. What a person has staged stays staged, and their other changes are not
touched. A task that is not of a plan starts from that commit.

The file is left uncommitted, and the address given all the same, where no branch is checked
out; where the branch is a task's or a plan's, which a commit would move from where salon
left it; where anything is under way (a merge, a rebase, a cherry-pick, a revert, a run of
picks, or paths left unmerged); where the address is asked for from a linked worktree and
not the main checkout; and where the commit cannot be made (an index lock, a refusal by git,
an ignore rule over a file not yet committed). Only the last is reported: with the task's
start, in the answer to a Desk's proposal, and by `plan address`. The next address that can
be committed takes the file as it then stands. The mark, not the commit, is what keeps a
number from being given twice. A Desk's proposal is given its `PR` number by the same
allocator, when it is proposed, and never twice. The task that comes of it is given its `TK`
number only when it starts. A proposal cannot be named in `after`: chaining is not built, and
the Desk proposes a dependent task once the first is approved.

The lock orders one address's commit against another's, not against salon's other git
commands in the main checkout. A task's merge or a landing's there at the same moment may
find git's lock taken and fail, as may the catalogue's commit.

The repository's branch therefore moves with each address. A plan's branch that is behind it
by this file alone counts as holding it: nothing is taken in, no check runs again, and an
approved landing still lands, by a merge where the branch is not checked out. Where it is
taken in with other changes, it counts against no check's carrying, and holds no taking in
back from a landing's checks.

| Kind | Code | What it is |
|---|---|---|
| Step | `ST` | A plan step |
| Decision | `DC` | A recorded decision |
| Finding | `FN` | Something a verifier or reviewer raised |
| Question | `QN` | Something put to the human |
| Task | `TK` | A request made to salon |
| Proposal | `PR` | A Desk's preview of a task, put to the person |
| Concept | `CN` | A project term with an agreed meaning |
| Desk | `DK` | A repository's long-running agent (section 16) |
| Interface | `IF` | A contract other work depends on |
| Resource | `RS` | Something external: a document, service, dataset |

Salon fixes the list of kinds. No project setting adds kinds.

Mechanics:

- **Defined in place.** An address is written where the thing lives, for example
  `- [ ] SAL-ST-42 The validator returns...` in a plan, so a plain text search finds the
  definition with no tooling.
- **The index is derived.** `docs/salon/index.json` maps each address to its kind, title,
  file and status. The driver rebuilds it by scanning; the only real state is the next number
  per kind. It is committed, and agents cannot write it.
- **Two tools for agents:** `resolve` (address in, title, location and status out) and `mint`
  (kind and title in, new address out, subject to the step being allowed to create that
  kind).
- **The driver checks every address** in a step's output and in files it changed. Unknown
  addresses fail the step.
- **Addresses are never reused or renumbered.** A withdrawn item keeps its address with a
  status of withdrawn.

### Open points

- **Branches.** Two branches minting from the same counter collide at merge. On one machine
  the allocator can live in the main checkout, outside any worktree, which avoids it. Several
  machines would need a different scheme (for example a per-task number block).
  Beads, Gas Town's issue tracker, chose hash IDs so as to need no allocator. The price is
  IDs that cannot be read or said, a collision chance it accepts at 25%, and IDs as easy
  for a model to make up as numbers are. One allocator stays the better choice on one
  machine. For two clones, a block of numbers or a sub-prefix for each clone keeps the IDs
  readable. (`research_notes/Multi agent coding orchestrator lessons/gastown_and_beads.md`.)
- **Concepts.** A concept register only earns its keep if something curates it. Section 16
  proposes that something.
- **Start small.** Proposed first use: steps, decisions and findings, since those are already
  being cited by hand in plans and reviews.

## 16. The Catalogue, and the Desk

Proposal, not decided. Raised 2026-11-24.

**Built 2026-11-26** (`plans/done/catalogue_plan.md`): the registrar's allocator, and nothing
else of the Catalogue yet. It gives the next address of any kind from
`docs/salon/catalogue.json`, under a lock, and tasks are the first kind to ask it. "One
allocator means no colliding numbers" holds within one clone of a repository; two clones
that both mint will collide, and that is not yet dealt with.

**Decided 2026-11-26** (`plans/desk_and_dogfooding_plan.md`), the human: "Yes, the Desk is
the agent; rename the registrar.", and of the new name, after "Library" and "Archive" were
weighed and found to mean other things here, "Catalogue is perhaps the best choice". The
function described first in this section was called the Desk until then and is now **the
Catalogue**: its code is still the registrar and its agent still the clerk. **The Desk** is
a repository's long-running agent, described at the end of the section. The Catalogue
keeps its design, and is reached as a tool that the Desk and other agents call.

The Catalogue is a named function of the orchestrator: the one place where addressable things are
registered and updated. Agents and the human bring requests to it; nothing else writes the
register.

It answers the two weaknesses of section 15 directly. One allocator means no colliding
numbers. One gatekeeper means the concept register is curated instead of accumulating.

### What it does

| Request | Effect |
|---|---|
| `register` | New entry of a given kind: title, short definition, where it lives, who proposed it |
| `update` | Change an entry, with a reason |
| `merge` | Fold one entry into another; the old address redirects to the survivor |
| `withdraw` | Mark an entry withdrawn; the address is kept, never reused |
| `resolve`, `search` | Read-only lookups, open to every step |

Any step may propose. The Catalogue decides.

### Two layers

**The registrar is code.** It validates the request, allocates the number, catches exact and
near-exact duplicates by normalised title, writes the entry, rebuilds the index, and logs an
event. Mechanical kinds (steps, findings, questions, tasks) need nothing more and are
registered at once.

**The clerk is an agent**, used only for kinds where judgement is needed: concepts, interfaces
and decisions. It runs with a fresh context and read-only access, sees the request and the
existing register, and returns one of: accept, merge into an existing entry, reject, or refer
to the human, with a reason. It answers the questions code cannot:

- is this the same concept as an existing one under another name?
- is the definition clear, and consistent with the entries it relates to?
- does this update clarify the entry, or change what it means?

The clerk is not in the requester's lineage, and its model is picked from the profiles like
any other step.

### Not blocking the requester

An agent usually needs the address straight away so it can cite it. So:

- the registrar issues the address immediately, with status **proposed**
- clerk requests queue and are processed in a batch when the requesting step ends
- if the clerk merges the entry into another, the proposed address becomes a redirect, and the
  driver rewrites citations in that step's output

### Changing what something means

A concept or interface that other work cites is a dependency. The Catalogue separates two kinds of
update:

- **Clarification:** wording improves, meaning does not change. The clerk may accept it.
- **Redefinition:** the meaning changes. This goes to the human, with the list of every place
  that cites the address, since each may now be wrong.

Each entry keeps a dated change line, and git holds the full history.

### Where the register lives

- Steps, decisions, findings and the like are defined in place, as in section 15. The Catalogue
  writes the address into the document.
- Concepts have no natural home, so the Catalogue owns one: `docs/salon/concepts.md`. One short
  entry each: address, term, definition of a few lines, related entries, status, last changed.
  It is a register, not a wiki.
- `concepts.md` and `index.json` are protected paths. Only the Catalogue writes them.

### How entries reach agents

- **Automatic expansion.** When a step's inputs cite an address, the driver adds that entry's
  title and definition to the step's prompt. The agent does not have to look it up, which
  deals with "an address means nothing alone".
- `resolve` and `search` for anything else.

### A risk specific to this design

Definitions are inserted into the prompts of future steps. The register is therefore a way
for one agent's text to reach many later agents, including ones it should have no channel to.
A confused or manipulated agent could register a "concept" that is really an instruction.

- The clerk screens for this: an entry describes what something is, and never tells a reader
  what to do.
- Expanded entries are labelled in prompts as reference material, under the same rule as board
  messages (section 9, invariant 8): they carry no authority and are not evidence.
- New concepts are visible to the human in the UI as they arrive.
- Isolation still applies. A verifier's prompt is not expanded with entries registered by the
  author during the task it is judging.

### Catalogues as a pattern

The Catalogue is one instance of a shape that recurs in this design: a piece of shared project
state with a single writer that takes requests, a deterministic core, and an agent clerk only
where judgement is needed. The same shape would fit:

- plan documents: the open question of who may edit a plan during a task (section 7, point 6)
  becomes "agents propose edits to the plan catalogue"
- model profiles (section 4)
- the project board's upkeep (section 9)

Proposed: build the concept Catalogue first, and only then decide whether to recast the others.

### The Desk as a repository's agent

Proposal, raised by the human 2026-11-25 while planning the page (`plans/done/canvas_plan.md`,
question 8): "We want long-running singleton orchestration agents for each repo, and
thinking about it, the Desk is sort of a repo-centric concept. But we don't want the
orchestrator to be the middle-man between user and specific task QA, plan refinement, etc -
this just pollutes that context window."

- Each repository has one Desk: a long-running orchestration agent, the only one of its
  kind there. The human talks to it about the repository: what is going on, what to do
  next, starting work.
- The human talks straight to a task's own user-facing agent about that task. Those
  exchanges do not pass through the Desk and are not in its context.
- An isolated agent still cannot be talked to (section 3).
- The page already draws this in made-up scenes: a Desk at the centre of a repository's
  region, with a conversation in the command bar.

**Decided 2026-11-26** (`plans/desk_and_dogfooding_plan.md`): **large work is previewed and
approved; small spends are not.** The human: "when an agent is about to create some large
chunk of work (like the Desk creating and starting a new Task), a preview of said proposal
should need approval from the user. Small spends are totally fine". Talking with an agent
needs no approval. Dispatching a task, and later a swarm or other spawned work, is put to
the human as a preview of what would be started, and starts when they approve it.

The Catalogue above and its clerk are left as they are. The Catalogue is code and its
clerk has a fresh context outside the requester's lineage; the Desk is a long-running agent
the human talks to, and uses the Catalogue as any agent does.

**Decided 2026-11-26**, in the same plan:

- The Desk is told what the tasks it dispatched did, briefly: a short summary reaches it
  when one completes or breaks. The human: "the Desk should receive short and succinct
  summaries from child tasks", "When they complete, or break, that is".
- There is no rule of its own for when the Desk is given a turn beyond the human speaking
  to it. The human: "this question is best left to the gate definition itself, and to the
  natural escalation chain that arises." A gate's definition says who it goes to, and an
  escalation goes up to whoever dispatched the work.
- **Built 2026-11-28** (`plans/desk_and_dogfooding_plan.md`, section B): the user is not
  the only one who gives the Desk a turn. An escalation of a task the Desk dispatched gives
  it one, once for each escalation. A human-gate step may say who it goes to, `user` (what
  no word means) or `desk`; the last gate of every workflow is the user's, and the validator
  refuses one that goes to the Desk (SAL009). A gate that goes to the Desk, on a task the
  Desk dispatched, gives it a turn when the task arrives there. The Desk decides no gate: it
  is told that the gate is the user's, looks at the task, and tells the user.

**Decided 2026-11-30** (`plans/done/plan_execution_plan.md`), the human: "the Desk should
execute on a plan basis, not a task basis." Not built.

- A plan is approved whole and has a branch of its own. Plans meet only in the
  repository's branch: a plan lands there in parts, at gates that are steps of it, and a
  step of another plan waits on the landing that carries what it depends on.
- A plan has an agent that owns it, the planner kept on, beginning from the plan and a
  note and not from the whole planning session.
- An escalation gives each agent above it a turn in order, which "can either solve (if
  within rights) or escalate further", and reaches the user last.

**Built 2026-12-15** (SAL-PL-32n): escalations without commands. `pass_up` takes `about` and
`line` as before, and may take a `title` of at most 60 characters and a suggested act as JSON,
`{ "act", "amount", "reason" }`, under the rules of a report's suggested act: no decline or
revert, an amount above zero and within the budget, a reason of at most 120 characters. The
owner's and the Desk's texts say to suggest an act and not to write a `salon` command, and to
say only what differs this time. The title and the act go with the line from the owner to the
Desk to the user, in the conversation's `PassedUp` and the plan log's `EscalationPassed`; an
escalation or a log from before has neither and is drawn as it was. The page draws an
escalation that waits on the person with its title and holder and its text folded behind a
button that opens it, in the column; the suggested act is the button of the escalation's
pending item in the conversation of the one who passed it up (see "where each item
appears" under the bar), with its question before acting, only where the toolbar still offers it. A plan out of budget offers the amount
suggested, else a quarter of the budget or what brings it past what is used, whichever is more.

**Built 2026-11-29** (`plans/done/desk_notes_plan.md`): the Desk keeps notes about its own
workflows. `notes.json` and its change log `notes.log.jsonl` are in the Desk's folder in the
machine's data folder, beside its conversation log, never in the repository. They are edited
only through the Desk's `note` tool (add, replace, remove) or by hand, each entry and the
file bounded, an excess refused and not dropped. They are carried at the end of the standing
text, and shown read-only on the Desk's node; the change log is not shown. Below them the node
shows the repository's last commits, up to 100, newest first, as a vertical history: subject,
author, time, and the task, plan or plan's step the subject names, as a link where that is on
the page. The notes are the Desk's own words: a note is refused
if a line begins with a salon line mark, or if 80 characters of it match, exactly, what
`task_status` or `task_changes` returned among the last 40 reads of this `salon desk` process.
Not caught: a paraphrase, a shorter copy, a change of case, a mark after other words on a
line, a read in another process, and other tools' output (`list_tasks`, file reads, `[Salon]`
reports). A change is told at the Desk's next run, not at the next turn: the text is built
once for each run.

### Open points

- **How much goes to the human.** Proposed: redefinitions need approval; new concepts are
  shown but not gated. If the register fills with noise, tighten it.
- **Cost.** Each clerk batch is a model call. Batching per step keeps it bounded, and
  mechanical kinds never use the clerk.
- **Who may propose.** Any step, or a right granted per step like spawning. Proposed: any
  step may propose, since the Catalogue can refuse; revisit if steps over-propose.
- **Where the Catalogue sits in the build order.** It needs the engine and the tool endpoint, so it
  follows the Claude Code adapter and boards.
