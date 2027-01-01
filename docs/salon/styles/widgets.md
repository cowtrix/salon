# Tables, forms and inspectors

Use one system for every data table and form in salon. A view supplies the data,
the rules for its values and the commands it offers. The shared controls draw it
and handle interaction. This applies to a single amount in a toolbar as much as
to a full inspector.

These are design rules for new work and migration. [The page manual](../manual/page.md)
describes what works today. The examples below describe behaviour, independent of
the names of the framework's types.

## Where a change belongs

1. **Share the control.** Use an existing control first. Where it falls short,
   extend it for all its callers. A second view of the same data uses the same
   field and column definitions. A page supplies neither its own table machinery
   nor a separate editor for an existing kind of value.
2. **Keep the boundary clear.** Callistemon.Blazor is the intended home of docking,
   tables, editors, form layout, validation feedback, menus and dialogs. Until
   adoption, share controls in `Salon.UI`. Keep salon's addresses, states, token
   formats and commands there when the framework arrives. Only `Salon.UI` should
   reference the library. Keep the rules that decide whether a change is allowed
   independent of the page. A static form such as pairing must still work without
   a live connection to Blazor.

## Tables

3. **Describe each column once.** Give the table and each row and column stable
   identities. Give a column a heading, a kind, a value and, where they differ,
   the values to show, sort, search and copy. Choose the initial order for the
   work at hand. Keep totals out of the sort.

   | Kind | Presentation and behaviour |
   |---|---|
   | Text | Align left. Search the full value. |
   | Long text | Show a meaningful preview and open the whole passage under rule 6. |
   | Integer, decimal, percentage, duration | Align figures and headings right. Use tabular numerals and sort by quantity. Put a common unit in the heading. |
   | Date and time | Sort by instant, including when showing an age. |
   | Boolean, enumeration, state | Show a consistent name or named mark. Give states a meaningful order. |
   | Progress | Show the amount as well as the bar. |
   | Reference | Open the thing named. For an address follow visual rule 19. |
   | Actions | Keep commands in a consistent position. Leave them out of search and sort. |

   Follow [language rules 22–27](language.md#numbers-and-time). For example, two
   amounts shown as `12.4M` may differ. Sort by the original count. Copying the
   value of `12,456,789` gives `12456789`. Keep zero distinct from a missing value.

4. **Make finding and comparing rows routine.** Offer the following through the
   shared table. Show only useful controls. A fixed three-row budget split needs
   no search bar. A sortable table still needs its headings in a narrow pane.

   - Activate a sortable heading to sort and again to reverse. Show the column
     and direction visually and announce them to assistive technology. Keep ties
     stable. Keep tests with their check when sorting Friction.
   - Search all searchable values, including text beyond a preview. Keep the
     parent of a match visible. Distinguish no matches from no data. Clearing
     search restores the rows in the chosen order.
   - Let people resize and reorder columns, hide and restore optional columns
     and reset the table. Remember those choices per table across visits.
   - Support keyboard navigation, selection and copying the full value. Offer
     a keyboard alternative to dragging and to commands reached by right click.

5. **Keep the reader's place.** Track selection by identity through refreshes,
   sorting and filtering. A command must never act on a different row that took
   the old position. If a selected row disappears, make that clear and prevent
   commands on the missing row. For large tables, draw just the visible rows
   where needed. Search, sort and keyboard access still cover the whole result.
   Follow [visual rule 20](visual.md#lists-in-a-column) and the
   [width rules](layout.md#width) for scrolling and stacking.

6. **Use the shared `LongText` preview** for a passage read on its own. Follow
   [visual rules 17 and 18](visual.md#longtext-previews-and-foldouts). Identify
   the row and column in the dialog. Let the reader select and copy the full
   text. Escape returns focus to the opener with the same search, order and
   scroll position. If the row has gone, return focus to the table. Keep any
   failure or decision visible in the row.

## Forms and inspectors

7. **Describe the value once.** The same field can appear in a property inspector,
   a dialog or a toolbar. Give it a stable identity, label, kind and current value.
   Supply a hint, unit, default, whether it is required or read-only and any
   further checks where needed. A default need not be the value of an empty field.
   Follow [visual rule 13](visual.md#scale-and-form) for alignment.

   | Kind | What the field can specify |
   |---|---|
   | Integer | Bounds and increment |
   | Floating point or decimal | Bounds, increment, places to display, precision to keep and rounding rule |
   | Text | Maximum length, permitted characters and whether it takes several lines |
   | Choice | Values, names and reasons a choice is unavailable |
   | Reference | Permitted targets and how to find them |
   | Boolean | Whether unset is distinct from false |
   | Collection | Item kinds, size limits and whether order can change |

8. **Keep editing separate from display.** Show the full editable value on entry.
   Showing `1.236` as `1.24` must leave `1.236` intact when the person edits a
   different field. Round a changed value only where the field specifies when
   and how to round. Show the result. A step of 1,000 on a spinner need not make
   1,500 invalid. Specify that restriction separately if it applies.

9. **Let the field supply its own checks.** Use the same constraints for the
   editor and its validation. A text limit applies to pasted text too. Never
   silently cut an answer to fit. A field can supply a further check and a form
   can check several answers together. The command checks the submitted values
   again against the current state.

10. **Protect the draft.** Keep partial input such as a minus sign while the
    person types. Show a problem beside the field on leaving it or trying to
    apply the change. Associate the message with the control. Say what would
    work, for example “At most 80 characters”. On a failed submission focus the
    first invalid field and retain the other answers. Keep the draft on a
    refusal or refresh. Show a conflicting change before overwriting either value.
    Make clear whether a valid edit acts immediately or waits for Apply. Cancel
    discards only unapplied edits.
