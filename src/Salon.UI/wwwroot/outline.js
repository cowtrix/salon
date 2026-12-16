// What the list needs that markup cannot do: the selected row is brought into view as the list is entered.

/** Scrolls whatever scrolls so that the row of that id is in view; where it already is, nothing moves. */
export function reveal(id) {
    document.getElementById(id)?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
}
