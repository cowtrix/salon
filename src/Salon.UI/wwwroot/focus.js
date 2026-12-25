// What giving the focus back needs that markup cannot do.

/** Whether something holds the focus: not so once what held it has left the page. */
export function held() {
    return document.activeElement !== null && document.activeElement !== document.body;
}

/** Scrolls whatever scrolls so that the element is in view; where it already is, nothing moves. */
export function reveal(element) {
    element?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
}
