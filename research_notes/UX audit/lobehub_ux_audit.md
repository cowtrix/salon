# LobeHub's ux-audit skill, and what salon could take from it

Research date: 2026-12-08. Read: the skill at
`github.com/lobehub/lobehub/.agents/skills/ux-audit/` on its `main` branch that day, through
the GitHub API: `SKILL.md`, `references/layer-1-static.md`, `layer-2-visual.md`,
`layer-3-dynamic.md`, `pattern-catalog.md` and the worked example `references/example/task-detail.md`
(about the first 120 lines). The `ux` skill it measures against, and its `acceptance` skill,
were not read. Under "What the skill says" everything is the skill's, paraphrased unless
quoted. Everything from "Against salon" on is the reader's.

The human, 2026-12-08: "Let's consider the skill here … and how we can fold it into our style
for salon's execution."

## The short of it

- The skill is a procedure for reviewing one screen at a time, with three ways of looking
  (read the code, look at a picture, drive the page) and one rule above the rest: **a verdict
  comes only from a way of looking that can see it.** A claim about how a view looks is not
  made from its code.
- Salon has already been bitten by exactly that. `visual.md` was drafted by an author who "has
  not seen the page", V1 of the styles plan was checked with "Nothing was rendered by the
  checker", and the look plan exists because reviewers "passed two plans of page work without
  seeing a page".
- Salon already has most of the machinery the skill assumes: `look` takes pictures, in dark or
  light and at a width, and drives the page with steps; `serve --mock <scene>` forces the
  states the skill forces with network throttling and fixtures. What salon lacks is the
  procedure and the rules a reviewer is held to.
- Four of the skill's ideas are worth taking whole: the layers and their limits, naming what a
  page of its kind is expected to have before reading its code, reporting what holds as well
  as what fails, and every audit ending with a change to the guide or a statement that none
  was needed.
- One idea pulls against a rule salon has: the skill warns against removing a control that
  seems redundant, where salon's language guide says a thing is named once in a view. They
  are about different things and can both stand; the guide should say where the line is.
- Its form does not fit: emoji severities, untranslated terms (回灌, 亮点), long worked
  examples kept as templates. Salon's guides are short numbered rules in plain sentences.

## What the skill says

### One surface, three layers

One screen per run; a whole-app sweep is "too much for a single pass". Re-run as the product
grows. Three layers, each with its own file:

| Layer | How | Catches | Cost |
|---|---|---|---|
| L1 static | read the route and feature code | missing states (empty, error, retry), draft not kept, absent patterns | cheap; every audit |
| L2 visual | pictures of the rendered page | hierarchy, the dominant control, spacing, contrast, truncation, dark and light, narrow widths | needs a render |
| L3 dynamic | drive the real journey and instrument it | in-progress and locked states, forced errors and empties, focus and keyboard, layout shift and paint timings | needs a running app |

A coverage matrix says which layer may conclude what. Code "misleads" on hierarchy: the trap
the skill names is ticking "one primary button" from a `variant` prop. Focus order and
keyboard reach are L3 only. Which of two variants is better is L3 with analytics, never L1
or L2.

L1's limits are stated as plainly as its uses: it cannot see a capability that was never
built, since "an entirely-absent affordance leaves no file:line"; and a comment or a prop name
that declares intent ("reads as one more choice", `isPrimary`) "is a claim, not a verdict",
to be confirmed on the render.

L2's one procedural rule: open every picture before citing it. "A cited screenshot you didn't
look at is a vibe, not evidence." Capture the set: the default state, and where reachable
empty, loading and error, at a desktop and a narrow width, in dark and light.

L3 walks a journey as ordered steps, asserting at each that the next is reachable, and forces
states with network emulation (offline, slow) and empty accounts. It measures CLS, LCP, INP
and long tasks by injecting observers, against Core Web Vitals thresholds. It warns that L3
is flaky and should only do what the others cannot.

### Ground rules

- **Evidence, not vibes.** Every finding cites `file:line`, a picture the auditor opened, or a
  captured value. "A wrong 'it's missing' is worse than no finding."
- **Benchmark the surface's class.** Before reading code, name what kind of screen it is and
  list what mature products of that kind offer. The skill's own miss: an OAuth consent screen
  audited against internal checklists, which missed that it had no way to switch account.
- **A variant comparison is about outcome, not craft.** Name the success measure first; a
  winner is never declared from code or pictures. The skill's own miss: it judged the richer
  onboarding better, and the organisation rolled it back for the plainer one because users
  "wanted the tool, not a chat".
- **A "redundant" control is a question of composition before subtraction.** Two controls with
  one intent often differ in scope (one question against the whole form); the fix is to show
  the scope by layout, not to delete one.
- **Report the good.** Strengths are findings, each with evidence, as the list of what the next
  change must not break, and as the right-hand example for a checklist rule.

### Severity

Three levels: breaks trust (lost input, a stuck state, an "empty" that hides a failure, a
send that fails silently); dead-ends or misleads (no way forward, an ambiguous state, no sign
of work under way); friction (inconsistency, redundant controls, missed disclosure). The third
"is the easiest to under-report": a pass hunting correctness glides past siblings styled
differently, so a deliberate second pass is made for small details.

### Output and landing

A report has the layers run, a table of patterns in use with a rating, a section of strengths,
ranked gaps (each with the rule broken, the layer and evidence, and a one-line remedy), and
feedback for the checklists. A run is finished when its findings are landed: every
trust-breaking bug fixed in the same run; every gap that generalises added to the `ux`
checklists with the audited surface as its wrong example, and every notable strength added as
a right example that sharpens the rule; and the report saved as a worked example. "If a run
genuinely surfaces no generalizable gap, say so explicitly … silence is not an acceptable
close."

### The pattern catalogue

Jenifer Tidwell's *Designing Interfaces*, by family: navigation (clear entry points,
breadcrumbs, escape hatch, deep-linking), layout (centre stage, titled sections, grid of
equals), input, commands (one prominent "done" button, smart menu items, preview, progress and
cancelability, undo), complex data (overview and detail, activity stream with an update
indicator), feedback (loading, failure and retry), getting started, and visual style. It is "a
checklist of names to look for, not a spec": an absent pattern is a finding only where the
surface clearly wants it.

## Against salon

### What salon already has

| The skill needs | Salon has |
|---|---|
| L1: the code of one surface | `.razor` in `Salon.UI`, and `WorldView` in `Salon.Core`, where what a view shows is decided |
| L2: a render, dark and light, two widths | `look`: paths, `width`, `height`, `dark`; pictures to the step's scratch directory, read with `Read` |
| L3: a driver | `look`'s steps: click, hover, type, press, wheel, drag, wait, picture; up to 20 a call |
| L3: forcing states | mock scenes: `failing-checks`, `merge-held`, `questions`, `loops`, `queue`, `sixty-finished` and the rest. A scene is a state made on purpose, with nothing to throttle or mock |
| A benchmark of rules | `styles/language.md`, `styles/visual.md` |
| Feeding findings back | the styles plan's proposal F: "the guide grows from use" |
| One surface per run | the styles plan's L3: "One step for each view when this is begun" |
| Independent verification | a reviewer on another model, read-only |

What salon lacks: performance numbers (no observer is injected; the page is a local Blazor
server, and layout shift matters mostly on the plane's passages); any statement of which
verdicts need which kind of looking; and any text that tells a reviewer of page work to look.

### Where the skill fits salon's own history

- The L3 and L4 passes of the styles plan were checked twice by read-only agents, and "two
  reads each found a further layer". Most of what they found was a name or state said twice
  where one view nests in another. That is the skill's friction tier and its warning that it
  is under-reported; salon found the same by doing it twice.
- Every "Checked … Nothing was rendered" in the styles plan is a verdict from L1 about an L2
  question. The skill's coverage matrix would have refused those ticks.
- A comment that claims intent is the skill's L1 limit; salon's own version is a label whose
  hint is meant to explain it, which only a hover shows.

### Where it pulls against salon

- **Redundant controls.** Language rule 0: "a thing is named once in a view". The skill: a
  control that seems redundant may be a sibling of a different scope. The two can be read
  together: a *name or state* said twice is removed; an *act* offered twice is kept only where
  the two act on different scopes, and the layout says which.
- **Strengths as a list to protect.** The skill keeps "don't regress" lists in prose. Salon's
  testing research of 2026-12-05 holds that a test which restates the code is worse than none.
  A strength belongs in the audit and, at most, as the right example of a rule; it becomes a
  test only after it has been broken, as salon's existing scans were.
- **Worked examples as templates.** The skill keeps 27 audits and warns each is "not current
  truth". In salon an audit is a task; its summary records it, and the guide records what
  generalised. A second store of audits would rot.
- **Fixing in the same run.** The skill fixes every trust-breaking finding in the audit. In
  salon an author does not review its own work: an audit is a review, and what it finds is
  work for a task after it.
- **Form.** Emoji, mixed languages and long paragraphs break `language.md` part 2.

### The surface class, for salon

The skill's best idea for salon may be the simplest: name what the page is and what pages of
its kind have. Salon's page is a monitor of long-running jobs with gates, close in kind to a
CI run page (GitHub Actions, Buildkite), a job queue's dashboard and an editor's side panels
(VS Code, which the human named for colour on 2026-11-28). What those carry that salon's page
might be audited for: a log that follows as it grows and can be stopped following; where a
running thing is and for how long; retry and cancel beside the failure; a link to the exact
line that failed; the same state shown the same way in the list, the detail and the tab title.
Whether salon wants each is the person's to say; the list is what an audit asks about.

## Ways to fold it in

From least built to most.

1. **A guide.** `docs/salon/styles/audit.md`: the rules of a review of page work, short, in
   salon's form. A reviewer given it knows which verdicts need a picture. Nothing built.
   Drafted beside this note.
2. **The reviewer's text.** One line in what a reviewer of page work is told: a verdict on how
   a view looks or behaves comes from `look`, or is said not to have been judged. This is the
   styles plan's proposal C with the layer rule in it.
3. **An audit as a task.** An author step that audits one view against the guides, with `look`,
   and writes its findings; a review that checks each finding's evidence; and proposals to the
   guide for what generalises. It writes `docs/salon/styles/**`, which no workflow may write
   today (styles plan, open point 7).
4. **A scene per state.** Where an audit finds a state no scene shows, the finding is a scene
   to add. Scenes are salon's state-forcing cookbook, and gaps in them are gaps in what any
   reviewer can see.

The reader's lean: 1 now, 2 with the styles plan's C, 4 as audits find them, and 3 once the
guides have been used by hand on a view or two.

## Not read or not checked

The `ux` checklists themselves, so what the skill means by "Read §1.1" and the like is
inferred from its use. The `acceptance` skill. Whether the skill's audits found what it says
they found. Nothing was run.
