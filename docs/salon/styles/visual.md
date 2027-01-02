# Visual style of salon's page

Every rule here is in force for whatever a change adds or touches in
`src/Salon.UI/wwwroot/salon.css` or the markup. Older styles that break one are no precedent:
do not copy them.

## Design for an IDE

Take Visual Studio as the reference. Think of finding a task in Solution Explorer,
comparing failures in the Error List and editing the selection in Properties.
The person should be able to keep all three in sight while work runs.

- **Make comparison easy.** Line up names, values and commands. Use compact rows,
  shared edges and a single divider between panes. Give space to the work. Keep
  labels legible, controls easy to hit and keyboard focus visible.
- **Keep tools in familiar places.** Put routine commands on the tool's own bar.
  Give less frequent ones a menu reachable by keyboard. A shortcut is a second
  way to reach a command. Avoid floating action buttons.
- **Use decoration sparingly.** Separate groups with alignment, space or a fine
  line. Avoid grids of cards for records, nested frames, decorative gradients and
  large headings above small amounts of data.
- **Use the same controls everywhere.** Follow [widgets.md](widgets.md) for all
  tables and forms, including a single field on a toolbar. A change to the theme
  belongs in one place.

## Choose a variable, never write a value

The `:root` of `salon.css` holds every value a rule may choose from. A rule names a variable
and never writes a value of its own:

| What | Variables | Rule |
|---|---|---|
| colour | `--text`, `--muted`, `--accent`, the states and the rest | 1 |
| family | `--sans`, `--mono` | 5 |
| weight | `--weight-plain`, `--weight-strong`, `--weight-heavy` | 6 |
| size of type | `--size-…` | 9 |
| line height | `--leading`, `--leading-tight`, `--leading-none` | |
| letter spacing | `--tracking-caps`, for uppercase only | |
| space | `--space-1` to `--space-6` | 10 |
| corner | `--corner-…` | 11 |
| shadow | `--shadow-…` | 12 |

- Right: `.note { color: var(--muted); font-size: var(--size-small); padding: var(--space-2); }`
- Wrong: `.note { color: #667; font-size: 0.83rem; padding: 0.35rem; }`
- `0`, `auto`, `inherit`, `none`, `transparent` and `currentColor` may be written. So may a
  `calc` or a `color-mix` of variables.
- **Where no variable fits, take the nearest.** A new one is a change to this guide: it goes in
  `:root` and in the table of its rule here, and the task's account says why none would do. A
  rule may set a variable for what is inside it, as a layer sets `--panel` and a state
  `--status`, but only to another variable.
- A value used for layout is not held to this: a width, a height, a grid's columns, a position.
  Nor is a line's thickness, which rule 4 gives.

`StyleVariableTests` holds this, and its failure names each line and the variables to choose
from. The older declarations that still write a value are listed in
`tests/Salon.UI.Tests/older-styles.txt`. A change that gives one of them variables deletes its
line. No line is added.

## Foundations

1. **Colour is by name.** Every colour is a variable set once for light and once for dark
   in `:root`: `--bg`, `--panel`, `--text`, `--muted`, `--line`, `--soft`, `--accent`, and
   one for each state (`--waiting`, `--running`, `--awaiting`, `--passed`, `--failed`,
   `--escalated`, `--paused`). Text on a state's fill is `--on-state`, and on a repository's
   hue `--on-hue`. Behind a dialog is `--scrim`. A tint is made with `color-mix` from a variable.
   - Right: `border: 1px solid color-mix(in srgb, var(--status) 45%, transparent)`
   - Wrong: `color: #b02323`
2. **A state has one colour everywhere**: on a badge, a mark on the plane, a border.
   - Work that waits on something other than the person takes the paused colour (`--paused`),
     and its sign is paused's square in outline; paused keeps the filled square. A link into
     it and the mark "next" take that colour too, as nothing runs there.
3. **One salon stylesheet.** Map the framework's theme to salon's variables once
   when adopting it. No salon component has a stylesheet of its own. No view
   restyles a shared control. No element has a `style`
   attribute for anything but a computed value: a meter's width, a place on the plane, a
   repository's own hue.
4. **Lines are `1px solid var(--line)`.** A heavier line (3px or 4px, in the state's
   colour) marks state on the edge of a block.
5. **Two type families.** `var(--sans)` for everything; `var(--mono)` for what is
   typed or copied: ids, addresses, paths, commands, code, diffs.
6. **Three weights**: `--weight-plain` (400), `--weight-strong` (600) for a name or a head,
   `--weight-heavy` (700) for a badge, a mark or an uppercase head.
7. **Motion is optional**: every animation and transition is off under
   `prefers-reduced-motion: reduce`.
8. **A hint is `data-tip`**, never `title`. A test holds this.

One rule besides: **an agent's words to the person are data for a form.** They are drawn
as parts with a shape of their own (`AgentReport.razor`: a verdict with an icon and a state's
colour, figures, a row for each finding with its detail closed), and the whole text opens
with one click. A block of prose stands only where the agent gave no form.

## Layers

The person, 2026-11-28: "We should consider the UX like a 3D stack, where the skin is the
base layer. The panels should then get lighter as they get closer (i.e. higher up in the
screen hierarchy. Chat window > side panel, modal is above both of those etc)."

In the stylesheet, not yet seen on the page by anyone:

| Layer | What | Variable |
|---|---|---|
| 0 | the skin, and the ground of any page | `--layer-0` |
| 1 | the frame: header, sidebar, the column | `--layer-1` |
| 2 | what drops over the frame: the bar's panel with the chat, a menu, the plane's key | `--layer-2` |
| 3 | a dialog | `--layer-3` |

- Each layer is lighter than the one beneath, in light and in dark, by a contrast of at
  least 1.08.
- The frame (header, sidebar, column) and a card on the ground are layer 1 and take the
  page's own variables; layers 2 and 3 set them again.
- A layer sets `--panel` (its own surface) and `--bg` (a well in it: a block of code, the
  bar's input; the colour of the layer beneath). A rule inside a layer names those and
  never a layer.
- `--soft` (hover, a chip) and `--line` are washes of the text colour, 7% and 14%, set once.
  They show the same on every layer, the ground included, and are never set again.
- `--muted` and each state colour read at 4.5 or more on every layer; `--muted` also on a
  hover. Tests hold the numbers (`LayerTests`).
- Text on a filled state colour (`--on-state`, set once for each scheme) reads at 4.5 or
  more in both schemes. So does the initial on a repository's icon, on every hue.
- A hint is above everything and is the one inverted surface.
- A new floating thing takes a layer; it does not take a colour.

## Icons

One pack, Lucide, kept whole in the repository as `wwwroot/icons/lucide.svg` and drawn with
`<Icon Name="x" />`; names are Lucide's (lucide.dev/icons). An icon takes the size and
colour of the text it sits in. An icon stands for an
act or a kind where people know it (close, send, back, add, expand, archive); it always has
a hint and a spoken name, and never stands alone for an act that ends something.

A current recommendation starts with `circle-check` in `--passed`, which has the hint and spoken
name "Recommends approving", then words in the colour of the text, the reason in quotation marks
as the agent's own. A stale one is `--muted` words with no icon. The shape of the icon and the
words tell the two apart without colour. Neither has a border or a fill, which would read as a
button.

## Scale and form

9. **Seven sizes of type.**

   | Variable | Size | For |
   |---|---|---|
   | `--size-title` | 1.45rem | the page's one `h1` |
   | `--size-heading` | 1.05rem | `h2`, a panel's head |
   | `--size-body` | 1rem | prose, messages, inputs |
   | `--size-small` | 0.85rem | tables, lists, controls in a row |
   | `--size-label` | 0.8rem | a field's label, a badge |
   | `--size-caption` | 0.72rem | uppercase section heads, counts |
   | `--size-inline` | 0.87em | code within a line, which follows the text it stands in |

   The plane's and the graph's drawn text is in units of the drawing. Those sizes get
   variables of their own when a change first touches them.
10. **Six steps of space**: `--space-1` to `--space-6`, which are `0.2`, `0.4`, `0.6`, `0.8`,
    `1.2` and `1.6rem`. Every gap, padding and margin is made of them, `0` and `auto`.
11. **Joined edges are square.** Use `0` for docked panes, tables, rows and adjoining
    controls where they meet. Use `--corner-mark` (4px) for code or a key,
    `--corner-control` (6px) for a separate control and `--corner-panel` (10px) for
    a floating panel. Reserve `--corner-pill` (999px) for a circle or a pill whose
    shape carries meaning.
12. **Three shadows**, by what floats: `--shadow-hint`, `--shadow-panel` for a dropped panel
    or drawer, `--shadow-dialog`. A ring that marks focus or selection is no shadow: it is
    `0 0 0 2px` and a colour variable.
13. **Align fields.** In an inspector put labels on the left and values or editors
    in one column on the right. Use compact rows. In a narrow pane or a form with
    long answers put the label above, with `--space-1` before the control and
    `--space-4` between fields. Use `--size-label` and `--muted` for labels.
    Keep read-only values in line with editable ones.
14. **At most one primary button in a view.** A tool window of routine commands
    needs none. Where there is a main act, put it first in its row, filled with
    `--accent`. The act that ends the thing is last and apart. `danger` is outlined, never filled,
    and never beside the primary without a gap. Everything else is plain.
15. **Uppercase is for section heads only** (`h3`), never a button or a field's label.
16. **A tool window has one job.** Give it a head, local commands where needed
    and a body. Related groups can share the body. Use tabs for peer views and
    adjacent panes for things people compare. A disclosure must pass rule 17.

21. **Space shows grouping.** The space inside a group is smaller than the space between
    groups. Rows of one list have one height and one gap.
22. **Colour is for state. The accent is for the main act, the selection, focus and links.**
    A label, a kind or a heading is never in the accent.
23. **A loop means work is under way.** Nothing else moves without end. Any other motion
    happens once, and explains a change.
24. **Row states are told apart.** Hover, selection, keyboard focus and a waiting state each
    look different, also when two fall on one row.

## LongText previews and foldouts

17. **A closed control shows what it holds, so the reader knows whether to open it.**
    It shows a count, a state or the first meaningful line. A control that shows only a
    name hides its content; it does not disclose it. What the reader needs in order to
    act is never closed: the current state, failures and decisions stay visible.

    A foldout is the wrong tool where:
    1. The closed label is only a title.
    2. The content is about five lines or rows or fewer.
    3. The parts are peers the reader moves among. Use tabs, and give each tab label its
       count.
    4. The content is what the reader came for.

    - Right: "Log 240" under a check's report: closed, with how many lines the run printed.
    - Wrong: a foldout headed "Details" or "Options" over its fields.

    The person, 2026-12-23: "Foldouts are bad progressive disclosure. They disclose
    nothing except a title of its contents. In pursuit of progressive disclosure it feels
    like we've mistaken that principle for just 'sweep everything behind a click' and that
    is not the philosophy."

18. **Choose by what the reader needs to keep in view.** Keep the current state,
    failures and decisions visible. Show a short answer in place.

    - **Use a `LongText` preview to read a passage on its own.** A landing account,
      brief or long explanation opens in a dialog. Closing it returns the reader to
      the same row without moving the list.
    - **Use a foldout to inspect detail alongside its neighbours.** A tool call opens
      between the agent’s messages. A task’s one-line summary expands into its facts.
      Give the foldout a heading that still helps when open, such as the tool and
      file name. Never use the first lines of the body as a heading above the same text.
      The closed heading must pass rule 17.

At a landing, write “Accounts” once. Identify each row by step letter and title.
Show a clip of the first meaningful line below it. Two accounts that start with the
same words must still be easy to tell apart.

Use the shared `LongText` control. The preview text, gap and trailing Lucide `expand`
icon form one button with one tab stop. Highlight the whole row on hover and focus.
Keep the icon visible as the text clips. Give the button a hint and a spoken name
that identifies the passage. Escape closes the dialog and returns focus to the button.
Where a label such as “Full account” already opens the text without a preview, keep it.

SAL-PL-46 covers the clickable preview and its use at landings.

## Shortcodes

19. **A shortcode is drawn as the badge** (`AddressBadge`): a `code` in `var(--mono)` on
    `--soft`, with the `4px` corner of rule 11. Its text is the exact shortcode and
    nothing else, so copying it gives the address. It has three states:
    1. The world holds a node with that address: the badge is a button, and pressing it
       selects that node.
    2. The world holds no node with that address: the badge is a plain mark, with no
       button and no tab stop.
    3. The address is the selected node's own: pressing the badge selects its text and
       selects no node.

    An address written in a message or other running text is the exception. The badge stands
    inside a link and holds what the author wrote, so a short form such as `PL-34d` stays
    `PL-34d`. One that salon does not know gets no badge: it is left as written, and a code
    span stays code. The selected node's own address opens as any link does and does not
    select its text. An archived task and a `PR` address have no node but have a place to
    open, so each is a link all the same.

    A note's id is not a shortcode and gets no badge.

## Lists in a column

20. **A list of data in a column shows all its rows in place.** No list folds its tail behind a
    count: the column scrolls. Three things are not this:
    - A log that grows without end may stop at a stated number, as the Commits tab does at
      100 commits.
    - A finished or archived group may be folded whole under its own heading.
    - In a comparison, the rows that are the same may be folded behind their count, where the
      rows that differ stand in place.

## Not yet covered

The plane (marks, edges, distances), the bar's dropped panel, the conversation,
widths at which the layout changes (one today, at 640px), and focus rings.
