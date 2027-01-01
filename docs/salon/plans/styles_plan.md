# Styles: how the page looks, how salon speaks, how the code is written

Not yet a plan of work. It records what was asked, what the code does today and a proposed
shape; steps are written once the open points are closed.

## Why

The human, 2026-11-28: "Can we consider a place for visual styles, user-facing language
styles, and coding styles in our `salon` flow? For instance I'd really like to work on how we
are labelling fields and designing our UI."

Two things are asked. One is of salon as a product: a repository's styles should have a
place an agent is given them from and a reviewer holds work against. The other is of this
repository: its own page needs its labels and layout worked on, and that work needs the
first to stick.

## Decided

2026-11-28, the human, having read the first drafts of the guides:

- **Words cost.** "We also must understand a core principle of UX design, in that words
  cost mental load for a human to read. So these short rules you propose are definitely
  needed, and a general redundancy and clarity pass is needed."
- **Show, do not explain.** "Generally, the purpose of the UX is to show data, *not* to
  explain it. Explaining the data and usage should be the role of tooltips."
- **Nothing said twice.** "Consider selecting the Desk: in the right panel, the word "Desk"
  appears 4 times, which seems redundant."
- **Colour by layer.** "Let's try to implement a color-scheme system for the non-skin
  display (i.e. panels, buttons, labels, etc) - I think VSCode does this really well. We
  should consider the UX like a 3D stack, where the skin is the base layer. The panels
  should then get lighter as they get closer (i.e. higher up in the screen hierarchy. Chat
  window > side panel, modal is above both of those etc)."
- **Icons.** "There are also many places where icons would be a better option, which lends
  credence to importing an icon pack to use." Which pack is open point 9.

2027-01-01:

- **The guides' rules are in force.** The human: "There's no point half-stating rules as
  "proposed" - an agent might ignore them". `visual.md` and `audit.md` are no longer drafts, and
  `AGENTS.md` names the guides. V4 brings the older styles to them. Rules 21 to 24 of
  `visual.md`, 27 of `language.md` and 14 of `audit.md` come from
  `research_notes/UX audit/unslop.md`.
- **Every styled value is a variable.** The human: "things like font size, color, text-family,
  all that stuff must be a set of css variables, i.e. you can't write css that just declares
  something like an in-line color, there is a set of css variables which are colors which you
  have to choose from. This would then apply to not just font-size, but our css variables in
  general." `visual.md` lists the sets, `:root` has them, and `StyleVariableTests` fails a new
  value written in a rule.

## What the code shows

- **One place carries standing knowledge to an agent.** `contextFiles` in `salon.json`
  (`CLAUDE.md` when not set) names files whose whole text goes in every prompt of every
  step, author and reviewer alike, read as committed on the task's branch
  (`Driver.cs`, `PromptBuilder.Build`). A style guide named there would reach every agent
  today with no code changed.
- **It is all or nothing.** A step that writes only tests is given the same text as one
  that writes the page. `AGENTS.md`, which `salon.json` names here, is about 120 lines; three guides would be in the
  prompt of every step whatever it touches.
- **This repository has no style guide.**
  - Visual: `src/Salon.UI/wwwroot/salon.css` is the only record, 758 lines. Nothing says
    which sizes, spaces and colours are the set to choose from, or how a field, a panel or
    a button is laid out.
  - Language: the human's review of 2026-11-26 (short conventional labels, "Run Location"
    not "Where it would run", explanation behind disclosure) is held only in the notes of
    the agent that has built salon by hand. No agent salon starts is told it. The plain
    style of `docs/salon` has reached the page because nothing says the page speaks
    otherwise.
  - Code: the rule on comments is in the human's own instructions outside the repository,
    which an agent salon starts is not given (design.md, "Initial agent state"). There is
    no `.editorconfig`. Warnings are errors, and that is all the build says of style.
- **Some rules are already tests.** No `title="` in a `.razor` file; nothing outside
  `Plane/` knows where anything is drawn; the forbidden-text scans. They hold where prose
  would not, and each was written after the rule was broken.
- **A reviewer is told nothing of style.** It reads the diff against the description.
- **No agent sees the page.** An author or reviewer reads `.razor` and CSS; nothing
  renders a view and shows it. `serve --mock <scene>` could be the thing rendered.
- **No workflow may write a guide** outside `docs/salon/plans`, `concepts`, `design.md`
  and `README.md`.
- **What the person says at a gate is lost.** A note sent with `revise` reaches one author
  once. A note about style is as true of the next task and is not kept.

## Proposed shape (the author's, open to the human)

**A. A guide is a file in the repository, of one of three kinds.** `docs/salon/styles/`
holds `visual.md`, `language.md` and `code.md`. Each is short rules, each rule with one
example of right and wrong taken from the repository. The person owns them: an agent
writes one only through a workflow with a gate.

**B. A guide is given to the steps it bears on.** `salon.json` names each guide with the
paths it applies to (`visual` and `language` to `src/Salon.UI/**`, `code` to `src/**` and
`tests/**`). A step is given a guide when its write scope meets those paths; a reviewer is
given the guides of the files the diff touched. Until this is built the guides are named in
`contextFiles` and every step has them.

**C. A reviewer holds the work against the guide.** Its prompt says so, and a finding
names the rule. A rule the reviewer cannot judge from the diff (how a view looks) it says
it did not judge.

**D. A rule that code can check becomes a check.** The guide marks each rule as checked by
a named test or by the reviewer's reading. Labels are the first candidates: a test that
reads every label on the page and fails on a sentence, a trailing colon, or a word outside
the guide's list of terms.

**E. The page can be seen.** A check renders named mock scenes to images; the reviewer is
given them, and the task's page shows them at the gate, before and after. Without this,
visual style is reviewed blind. It is the largest part and can come last.

**F. What the person says about style is kept.** When work is sent back at a gate with a
note that is a rule and not a fault of this one task, the Desk proposes a change to the
guide as a task of its own. The guide grows from use, as the tests in "What the code
shows" did.

**G. This repository's guides are written first, by the person and an agent together.**
Before any of B to F: `language.md` and `visual.md` drafted from the page as it is and the
review of 2026-11-26, argued over, then an audit of every label and view against them, then
tasks that mend what the audit found. This is the work the human asked to do, and it is
the test of whether a guide is of any use to an agent.

The order to build in, as proposed: G with the guides in `contextFiles`; C; D for labels;
F; B; E.

## Open

1. **Does the work on labels and layout begin now, by hand, or wait for salon to carry it?**
   The author leans to now: the guides are documents, and writing them needs the person's
   eye more than any tool.
   - 2026-11-28, the human: "Sounds good, and yes let's begin now". So G is begun by hand,
     with the guides drafted from the page as it is.
   - 2026-11-28: first drafts are `docs/salon/styles/visual.md` (from the stylesheet; the
     author has not seen the page) and `docs/salon/styles/language.md` (from an inventory
     of about 565 strings). Neither is yet the person's, and neither is in `contextFiles`.
2. **One guide for language, or two?** What the page says (labels, states, errors) and what
   the documents say (plans, summaries, commit messages) are different styles here. The
   author leans to one file with two sections.
3. **Where do the guides live?** `docs/salon/styles/` keeps them with salon's other files;
   a repository may already have its own elsewhere, so `salon.json` names the paths.
4. **Is a guide given by path (B), or does every step have every guide?** The second costs
   tokens and attention on each step and needs nothing built.
5. **May a reviewer fail work on style alone?** The author leans to yes for a rule the
   guide states, and to no for taste the guide does not state, which the reviewer may
   mention and not fail on.
6. **How is the page shown to an agent (E)?** Images need a browser on the machine and a
   model that reads images. The rendered markup of a scene is cheaper and says nothing of
   how it looks.
7. **Which workflow writes a guide?** `docs` with `docs/salon/styles/**` added to its
   scope, or the planning workflow of `SAL-PL-5-ideation-and-suggestions.md`.
8. **Is the code guide worth writing before it has been broken?** The comment rule is
   known. Beyond it the author would write nothing until a review finds something.

9. **Which icon pack?** It is kept in the repository, not fetched by the page. Codicons
   are the set VS Code uses (the icons are under CC BY 4.0, which asks for credit); Lucide
   (ISC) and Tabler (MIT) are larger and ask for none. The author leans to Lucide: about
   1,500 icons at one stroke weight, each a small SVG that can be copied in one at a time.
   - 2026-11-28, the human: "Lucide sounds like a good choice - perhaps we can import it
     while we wait." Imported whole as one sheet, `lucide-static` 1.82.0 from the npm
     registry with its checksum matched: `src/Salon.UI/wwwroot/icons/lucide.svg` (2,437
     icons, 620 KB, fetched once by the browser) and `lucide.LICENSE` beside it. An `Icon`
     component draws one by name from the sheet. Not yet built or used.

10. **How is a view audited?** 2026-12-08, the human asked that LobeHub's ux-audit skill be
    folded in. Read in `research_notes/UX audit/lobehub_ux_audit.md`; a first draft is
    `docs/salon/styles/audit.md`, a fourth guide beside the three of A. Its core is that a
    verdict on how a view looks is made only from a picture (`look`), which bears on C and
    E. Not yet the person's.

## Steps

Steps for this repository's page (G). The parts that change salon itself (B to F) have none
yet.

Colour and form:

- [x] **V1** The stylesheet has four layers, `--layer-0` to `--layer-3`, each lighter than
  the one beneath in both light and dark. The skin and the page's ground are 0; the header,
  the sidebar, the column and a card on the ground are 1; the bar's dropped panel, the skin menu and the plane's
  key are 2; a dialog is 3. A layer sets `--panel` and `--bg` for what is inside it, so no
  rule inside a layer names a layer. `--soft` and `--line` are washes of the text colour,
  set once, so they show on every layer (changed 2026-11-28 from a mix made again in each
  layer, which left the ground without a hover colour).
  Checked 2026-11-28 by a read-only Opus agent at `22be4ab`, the third check: the step's
  terms hold. Steps between layers 1.09 to 1.14 light, 1.13 to 1.17 dark; muted text at
  least 4.79 on every layer and its hover; `--soft` 1.13 to 1.21 and `--line` 1.30 to 1.48
  against each layer. Nothing was rendered by the checker; the author saw the list skin in
  both schemes. Its faults mended after, unchecked by another: a badge's text is now mixed
  toward the text colour and tested at 4.5 on its tint; the plane's key paints its layer;
  no mix nests `--line`; markdown code and table heads use `--soft`.
  Left: a state colour on a hover is below 4.5 in places (4.07 at worst, light ground);
  an active sidebar link has no hover; `LayerTests` holds no least strength for the washes
  and lists its surfaces by hand.
- [ ] **V2** A scheme is a named set of the colour variables. The page follows the system's
  light or dark unless the person chooses a scheme, which this browser remembers; a second
  dark and a second light scheme exist to prove a scheme is only its variables.
- [ ] **V3** No colour is written outside a scheme: the four `#fff` and the shadows' `rgba`
  become variables.
- [ ] **V4** Type sizes, weights, line heights, letter spacing, spaces and corners are
  variables, and every rule uses one (`styles/visual.md`, "Choose a variable, never write a
  value"). The variables are in `:root`. Left: the 818 older declarations of
  `tests/Salon.UI.Tests/older-styles.txt`, until that list is empty.
- [ ] **V5** An icon pack is in the repository with its licence, an `Icon` component draws
  one by name, and the symbols typed as text today (« » × ↵ ← ↑ + ▾ ▸) are icons, each with
  a hint and a spoken name.

Words:

- [x] **L1** The person has settled the terms table of `styles/language.md`. 2026-11-28,
  the human: "the L3 language pass all looks good." So the table and the rules stand as
  written, and L3 is done against them.
- [x] **L2** The Desk's panel says each thing once: the kind, the name, the crumb and the
  disclosure do not all say "Desk".
  As built: the crumbs hold only what is above the selection, for every kind; the kind's
  line is left out where it would repeat the name; what a Desk is, is a hint on an icon
  beside the name; the Repository row is gone, the crumb being it.
  Checked 2026-11-28 by a read-only Opus agent at `22be4ab`: holds for what is seen, and
  the hint is not described twice while shown. Its faults mended after, unchecked by
  another: the icon is spoken as "About", not "About the Desk"; the heading is spoken as
  kind and name without the state its badge says; a crumb's and the close button's hint
  equal their spoken names, so neither is read twice.
  Left for L3: "Waiting on you" is a count's label, a heading and each listed task's badge
  in the same panel. No test runs `tooltip.js`.
- [ ] **L3** Every view has had a pass against `styles/language.md`: the terms, one word
  for one state, nothing said twice in a view. One step for each view when this is begun.
- [ ] **L4** No view carries a sentence that explains; each such sentence in the inventory
  is a hint, behind a disclosure, or gone.
  Noted by the human, 2026-11-28: "some more awkward language, e.g. "It had stopped at step
  implement. Step 'implement' failed and has no loop." in the task state". Two sentences
  name the step twice, in the past perfect, and "has no loop" is the engine's word, not the
  person's. Where it comes from: `TaskDetail.razor` writes "It had stopped at step …" and
  appends the escalation's reason, which `Planner.cs` writes as a sentence ("Step '…' failed
  and has no loop." / "… its loop limit of N is used up.") and the driver stores in the
  task's events. The same shape: "It had been approved and was not merged. …" and "It had
  stopped for budget: …" in `TaskDetail.razor`. A mend has to show the step and the cause
  as data (a "Stopped at" row, a cause from a short list), since a task already ended keeps
  the sentence it was given.
  The human, 2026-11-28: "It's also awkward to use the "it" subject - the context of
  selection already makes the subject clear, so we should just say "Stopped at
  `Implement`"". Done for the three lines in `TaskDetail.razor` and written into
  `styles/language.md`, rule 0. The reason after it is still the engine's sentence.
  A pass of 2026-11-28 over every view (`00139c8` to `466c233`), for L3 and L4 together:
  banners begin with the state and name the step in code ("Escalated at `check`.",
  "Waiting on you at `approve`", "Stalled at `implement`" with what it means as a hint);
  empty records, an unstarted step and a replaced gate attempt say it once; state badges
  are in sentence case (`StatusBadge`); a link's state and counts are plain values; the
  Desk's panel lists what waits on you once, the count in the heading; the list leaves out
  a row's badge where its group heading says the state; reject asks "Reject? This ends the
  task." with Reject and Cancel; explanations in the widgets, the empty pages and the
  folder picker are gone or hints; the plane's key uses the terms table's words.
  Seen on the page in light: the list, a selected Desk, a task at its gate, a running task.
  Known to be left, the author's list: a task at its gate says "Waiting on you" in its
  badge, its banner, its graph and its step; a Desk's badge reads "Waiting" beside
  "Idle."; a gate's graph node says "decided by a user"; every list row says "Task";
  `ChooseView`'s two sentences on what work does meanwhile; "In a terminal in …:" where
  the server has no commands; the usage page was not read.
  Checked 2026-11-28 by an Opus agent, read-only, at `466c233`, every view read in full:
  L3 DOES NOT HOLD (ruled-out words still on the page; "Waiting" beside "Not started";
  name and state shown twice in the column for a task, a step, a gate and a link) and L4
  DOES NOT HOLD (four sentences that explain, in the bar's panel, the choice widget, the
  change view and the layout's banner). Mended in `9deba37`, not yet read by another:
  the column shows one head (`TaskDetail` and `StepDetail` take `Head`); a banner says
  only what the badge does not ("At `approve`", "By Sean", "575 of 500 tokens"); the
  terms' words for At limit, Over budget, Note, Unarchive, Not started; an idle Desk has
  no badge; a link is headed by its kind with its state as a badge; the engine's
  escalation reasons no longer name the step ("Failed with no loop.", "Loop limit of 3
  used up.", "Cannot be done as asked: …"); the Attempt row is gone, the tab saying it.
  Left from that check, not mended: `abandon` and `revise` in the terminal hints beside
  Decline and Send back; "In a terminal in …:" with its colon; `Format.NoValue` is "–"
  against rule 26; the usage page names no time zone (rule 25); a list row says "Agent"
  where the column says Author or Review; a task ended before `9deba37` keeps the old
  reason sentence.
  Checked again 2026-11-28 by a second Opus agent, read-only, at `1bbcfb1`: L3 DOES NOT
  HOLD (a task's state in the list by one word and in the column by another, "Passed"
  beside "Merged"; a decided gate badged "Passed" over "Approved by …"; names and
  addresses still said twice) and L4 DOES NOT HOLD (no paragraph that explains was found;
  the verdict rests on the keys read out as the list's and plane's spoken names, "decided
  by you" on the graph, a refusal that explains, and the engine's sentences). Mended
  after it, not read by another: the list words a task's state as the column does; a
  step's badge in the column is the step's own word; the keys are a description, the
  names "Tasks" and "Plane"; the gate's graph text is gone; "No loop to retry" and "Loop
  limit of 3 used up" without stops; a merge held reads "Conflicts with main in …" under
  "Not merged"; Details says Folder for a path and leaves out the address the column's
  head shows; the widen and sidebar buttons have spoken names; smaller words in the
  widgets, the picker and the page title.
  Left from the second check: the plane's hover and the spoken names still say a task's
  state the old way ("passed" for Merged); a stalled task is badged "Running" over a
  "Stalled" banner; on a task's own page the graph, the banner and the step view each
  name the selected step; a selected attempt has two heads and its tab; the Budget and
  Change tabs open panels headed the same; a link's From repeats its last crumb; a task
  declined while running or at a gate reads "By Sean · Stopped at … · Stopped while it
  ran, by Sean." (the engine's words, `Driver.cs`); "back 0 of 3" on the graph; a bare
  "By Sean" where no reason was given; `DecideCommands.Step` is no longer used in its
  question; the collapsed "+" has no spoken name; a repository's page names it in its
  heading and its first row.
  Neither step is ticked. Two reads each found a further layer; what is left is mostly
  where one view nests in another, and where the engine writes a sentence the page shows.
- [ ] **L5** A test reads the page's labels and fails on a sentence, a colon, or a word the
  terms table rules out.

Seeing:

- [ ] **S1** The author of a change to the page can see it: a script renders named mock
  scenes to images with a browser already on the machine, in light and dark.
  A first script works from the author's scratch folder: it starts `serve --mock` with a
  data folder of its own, has headless Edge take each address in both schemes, and stops
  the server. The list skin and the column render; the plane comes out empty. It is not
  yet in the repository.
