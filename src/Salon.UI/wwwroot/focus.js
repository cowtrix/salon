// What giving the focus back, and keeping it in a dialog, need that markup cannot do.

/** Whether something holds the focus: not so once what held it has left the page. */
export function held() {
    return document.activeElement !== null && document.activeElement !== document.body;
}

/** Scrolls whatever scrolls so that the element is in view; where it already is, nothing moves. */
export function reveal(element) {
    element?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
}

const CONTROLS = 'a[href], button, input, select, textarea, summary, iframe, [tabindex]';

/** Focuses the dialog's first control, or its last: the first of them that takes the focus. */
function enter(backdrop, last) {
    const controls = [...backdrop.querySelectorAll(CONTROLS)].filter(e => e.tabIndex >= 0
        && !e.matches('.focus-turn')
        // Tab goes to the chosen radio of a group and to no other.
        && !(e.type === 'radio' && !e.checked && backdrop.querySelector(`input[type="radio"][name="${CSS.escape(e.name)}"]:checked`)));
    for (const control of last ? controls.reverse() : controls) {
        // A control that is disabled or not shown does not take it.
        control.focus();
        if (document.activeElement === control) {
            return;
        }
    }

    backdrop.querySelector('[aria-modal="true"]')?.focus();
}

// Tab past either end of a dialog reaches the empty span there.
function turn(e) {
    const span = e.target;
    if (span instanceof Element && span.matches('.modal-backdrop > .focus-turn')) {
        enter(span.parentElement, span === span.parentElement.firstElementChild);
    }
}

// Tab from outside the dialog on top, where the focus is before the dialog takes it or once what held it has gone.
function tab(e) {
    if (e.key !== 'Tab' || e.defaultPrevented || e.ctrlKey || e.altKey || e.metaKey) {
        return;
    }

    const backdrop = [...document.querySelectorAll('.modal-backdrop')].at(-1);
    // Another modal layer, such as the notice of a lost connection, keeps its own.
    if (backdrop?.checkVisibility() && !backdrop.contains(document.activeElement) && !document.activeElement?.closest('[aria-modal="true"]')) {
        e.preventDefault();
        enter(backdrop, e.shiftKey);
    }
}

/** Keeps Tab and Shift+Tab inside every dialog drawn on a backdrop that has the spans; once is enough for them all. */
export function keepInside() {
    // A listener already added is not added again.
    document.addEventListener('focusin', turn);
    document.addEventListener('keydown', tab);
}
