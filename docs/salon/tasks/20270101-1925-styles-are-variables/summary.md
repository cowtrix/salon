# The style rules are in force, and every styled value is a variable

Work done by hand on 2027-01-01, with the person.

## Why

`visual.md` held rules marked "Proposed" since 2026-11-28, and `AGENTS.md` did not name the guide. In that time the
stylesheet went from 31 sizes of type to 40, and from 73 paddings to 105. The person: "There's no point half-stating
rules as "proposed" - an agent might ignore them", and then "you can't write css that just declares something like an
in-line color, there is a set of css variables which are colors which you have to choose from."

## What was done

- **The guides' rules are in force.** `visual.md` and `audit.md` are no longer drafts. A few rules are new, from a study
  of `unslop` (`research_notes/UX audit/unslop.md`). `AGENTS.md` sends planners, authors and reviewers to the guides.
- **`:root` of `salon.css` holds the sets to choose from**: type size, weight, line height, letter spacing, space,
  corner and shadow, beside colour and two families. `visual.md` opens with the rule.
- **Every raw colour, family and shadow in a rule became a variable.** Some shadows changed slightly, and the error bar's
  text is dark in the dark scheme.
- **`StyleVariableTests`** fails where a rule writes a value of its own. Its message names the line and the variables to
  choose from, as the person asked: it "should clearly explain the fix". `older-styles.txt` lists the 818 older
  declarations that still write one, and only gets shorter.

## Checks

The first tier passed, 14,076 tests, before the test's messages were rewritten. The page's tests passed after it, 5,293.
Bad styles put in by hand failed the test. One view of the made-up page was looked at, in dark only. The process tier
was not run, and no other agent checked the work.

## Not done

- **The 818 older declarations** (styles plan, V4).
- **Opacity, stacking order and the times of animations** may still be written as values.

## Friction

- **A guide that no agent is told of holds nothing.** The rules were right for five weeks and the page drifted from them.
- **An edit by hand to `salon.css` holds up landings** that touch it until it is committed, and most days some do.
