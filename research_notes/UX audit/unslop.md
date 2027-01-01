# The unslop skill, and what salon's style guides could take from it

Research date: 2027-01-01. Read: `github.com/heydamir/unslop` at `86c7e48`: `README.md`,
`SKILL.md`, `references/signs.md` and `tokens.md` whole, and part of `effects.md`. Not read:
`visuals.md`, `refs.md`, `rtl.md`, `cjk.md`, the scripts and the examples. Unslop is by Damir
Sokolovsky (@heydamir), CC BY 4.0: wording copied from it needs that credit.

Salon's side was read from the four guides and measured in `salon.css`. **The page was not
looked at**, so nothing here is a verdict on how it looks (`audit.md`, rule 1).

The person, 2027-01-01: "see what lessons we can take into salon design rulesets".

## The short of it

- Salon's page has few of the signs unslop hunts. Its guides already cover much of the rest.
- The larger lesson is about form. Unslop gives exact values and a list of signs, each with its
  fix. Salon's equivalents, rules 9 to 16 of `visual.md`, have been "Proposed" since
  2026-11-28, and the stylesheet has moved away from them since.
- Six rules are worth adding. Several of unslop's rules should be refused, and the guide should
  say so where an agent might bring them in by habit.

## What unslop is

A prompt for an agent that restyles one screen: look, audit against the signs, decide how much
to change, state a direction and wait for approval, fix in nine ordered passes, check, report.
Its central claim is that "Slop spreads color and effects over the chrome" and craft keeps the
chrome quiet.

It is one designer's taste. The repository has no evidence that the rules improve a screen; its
tests cover only its scripts. Much of it is for landing pages.

## What salon's stylesheet shows

Distinct declarations in `salon.css`, counted the same way at each date:

| | 2026-11-28 | 2026-12-14 | 2027-01-01 | `visual.md` proposes |
|---|---|---|---|---|
| `font-size` | 31 | 33 | 40 | 6 |
| `padding` (all sides) | 73 | 80 | 105 | 6 steps |
| `gap` | not counted | not counted | 34 | 6 steps |
| `border-radius` | not counted | not counted | 12 | 4 |

- No size, space or corner was a variable when this was counted. They became variables of `:root`
  later on 2027-01-01.
- Uppercase is set in 13 rules. Rule 15 allows section heads only. Field labels (`.facts dt`)
  and kind tags (`.outline .row .kind`, `.transcript .kind`, `.widget .tool` and others) break it.
- `.transcript .kind` is drawn in `--accent`, though it is neither an act nor a selection.
- There is no hue gradient, glow or gradient text. By their selectors, the endless
  animations mark running work, a live link or an agent answering.

**A likely cause is reach.** `AGENTS.md`, the one file in `contextFiles`, tells a planner and a
reviewer to read `layout.md` before drawing on the page. It names `language.md` only for agents'
texts, and never names `visual.md` or `audit.md`. So an agent salon runs is not told of them.

## Worth taking

Written into the guides as rules the same day: `visual.md` 21 to 24, `language.md` 27 and
`audit.md` 14, with the table of signs. Rules 9 to 16 of `visual.md` lost their "Proposed", and
`AGENTS.md` now names the guides. What is above describes salon before that.

1. **Space shows grouping** (`visual.md`, with rule 10). "The space inside a group is smaller than
   the space between groups. Rows of one list have one height and one gap." Rule 10 says which
   steps exist and not how to choose between them.
2. **Colour is for state; the accent is for the main act, the selection and focus**
   (`visual.md`). "A label, a kind or a heading is never in the accent." Links keep it.
3. **A loop means work is under way** (`visual.md`, with rule 7). "Nothing else moves without
   end. Any other motion happens once, and explains a change." True today, and unwritten.
4. **Row states are told apart** (`visual.md`). "Hover, selection, keyboard focus and a waiting
   state each look different, also when two fall on one row."
5. **A change or a comparison names what it is against** (`language.md`, numbers). "12k over
   estimate", never "+12k" alone. Figures in a column use tabular numerals.
6. **How much to change is decided first** (`audit.md`, before "Findings"). "A view that breaks no
   rule is left as it is. An audit with few findings proposes those fixes alone, and no new
   direction." Unslop: "Never change a good screen just to make it different."

Two matters of form:

- **A table of signs in `audit.md`**: what a reviewer can spot, the fix, the rule. Begin with what
  salon has really got wrong: a size not in the scale, uppercase on a field's label, an accent on
  a kind tag, a name said twice, a foldout headed only by a title, a sentence that explains.
- **The order of repair for V4**: space, then colour, then type, then corners, each over the whole
  stylesheet. Unslop puts spacing first "because everything else reads differently once the
  rhythm is right".

One open question for the person: unslop has each product state its character, and one small
detail only it would have. `visual.md` has no such line. The plane is the obvious candidate.

## To refuse

| Unslop | Salon |
|---|---|
| No emoji in the interface | A task's, a plan's and a Specialist's emoji is its identity, chosen for it. Lucide stays the set for acts and kinds |
| Weights 400 and 500 | Rule 6: 600 and 700. Dense small text needs the difference |
| No uppercase labels at all | Rule 15: section heads only |
| Spacing on a 4px grid | The proposed steps are 3, 6, 9, 12, 18 and 24px at the page's 15px root. One scale matters, not which |
| Icons fixed at 16 or 18px | An icon takes the size of its text |
| One bright element on each screen | On a monitor, what waits or has failed must stand out, and there may be several or none |
| Cards of varied widths, a main chart | Salon's page is lists, a graph and a transcript |

Heroes, generated images, effects and the story video do not apply. The right to left and CJK
references would matter only if the page were translated.

## What to do, in order

1. Done 2027-01-01: `StyleVariableTests` fails when `salon.css` gains a value that is not a
   variable. The older ones are in `older-styles.txt`, which may only shrink.
2. V4 brings the stylesheet to the scale and empties that list. It is looked at in light, dark and
   below 640px.
