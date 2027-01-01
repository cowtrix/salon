# Auditing salon's page

How a view of the page is reviewed against `visual.md`, `language.md` and `layout.md`. Drawn
from LobeHub's ux-audit skill and from unslop by Damir Sokolovsky (@heydamir); the readings are
in `research_notes/UX audit/`.

## Three ways of looking

| Way | How | May conclude |
|---|---|---|
| Read | the `.razor`, the stylesheet, and `WorldView` where what is shown is decided | a state with no branch, a word on the page, a label against the terms, an act with no refusal |
| Look | `look` at a scene, light and dark | what is seen: hierarchy, which control stands out, spacing, contrast, what is cut off, a name said twice on the screen |
| Walk | `look` with steps: click, hover, type, press | a hint, focus and keys, what a click leads to, a state reached only by acting |

1. **A verdict comes only from a way that can see it.** How a view looks or what a click
   does is never judged from its code. A verdict not reached is written "not looked at",
   and the step is not passed on it.
   - Wrong: "One primary button" from a `class="primary"` in the markup.
2. **A picture is opened before it is cited.** One not read is not evidence.
3. **A comment, a class or a name that says what is meant is a claim.** It is held to the
   picture: a hint meant to explain a label is checked by hovering.
4. **Every finding names its evidence**: a file and line, a picture, or a walk's steps.

## Scope

5. **One view at a time**, in the scenes that show its states: a task running, at its gate,
   escalated, declined; empty and full lists. A state no scene shows is a finding, and its
   remedy is a scene in `Salon.Mock`.
6. **Light and dark, and the narrow width** (below 640px), for every view looked at.
7. **Before the code, what a view of its kind is expected to have.** Salon's page is a monitor
   of long-running jobs, of the kind of a CI run's page: where a thing is and for how long,
   retry and stop beside a failure, the line that failed. Something the view should have and
   does not is a finding, though no code points to it.

## Signs

Look for these first. Each has been found in salon's page or its stylesheet.

| Sign | Fix | Rule |
|---|---|---|
| A colour, size, weight, space, corner or shadow written as a value | The nearest variable of `:root` | `visual.md`, "Choose a variable, never write a value" |
| Uppercase on a field's label or a kind | Sentence case | `visual.md` 15 |
| A label or a kind in the accent | `--muted` | `visual.md` 22 |
| A foldout headed only by a title | A count, a state or the first line; or no foldout | `visual.md` 17 |
| A name or a state said twice | Once | `language.md` 0 |
| A sentence that explains | A hint, or nothing | `language.md` 1 |

## Findings

14. **How much to change is decided first.** A view that breaks no rule is left as it is. Few
    findings are mended alone, with no new direction for the view.
8. **Three severities.**
   - **Misleads**: a state shown wrongly, a failure shown as empty or passed, a decision or a
     typed note lost, an act that fails with no word.
   - **Stops**: no way on from a state, a state that cannot be told from another, work under
     way with no sign of it.
   - **Friction**: a name or state said twice, siblings drawn differently, a word against the
     terms, a control with no spoken name. The easiest to miss: make one pass for it alone.
9. **What holds is reported too**, briefly, with its evidence: it is what the next change must
   not break. It becomes a test only once it has been broken.
10. **A word said twice is removed; an act offered twice is not, at first.** Two controls for
    one act may act on different things, a step and its task; the remedy then shows which by
    where each stands.
11. **A finding names the rule it breaks**, by guide and number: `language.md` 0. One that
    breaks no rule is taste, and is said as taste.

## Closing an audit

12. **An audit changes nothing on the page.** What it finds is work for a task after it.
13. **An audit ends with a change to a guide, or the statement that none is needed.** A
    finding that would recur in another view is a rule, or a sharper example of one. Silence
    is not an ending.

## Not yet covered

Timings and layout shift (`look` measures neither), the plane's passages, which change over
time, and comparing two skins, where neither code nor pictures can say which serves better.
