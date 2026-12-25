// At 640 pixels and below the column is the whole page while it is open over a selection (salon.css). This keeps the
// focus and scroll of each selection for the way back, and lets Back leave a chat or a dialog before the selection.
const narrow = window.matchMedia('(max-width: 640px)');
const places = new Map();
let owner = null;
let at = '';
let returning = false;
let settling = false;
let stepped = false;
let chatWasOpen = false;

// The selection the column is open over; empty where it is closed or nothing is selected, and the skin is shown.
const shown = () => {
    const world = document.querySelector('.world');
    return world?.classList.contains('detail') ? world.dataset.at ?? '' : '';
};
const place = key => places.get(key) ?? places.set(key, {}).get(key);
const holder = key => document.querySelector(key ? '.world .column' : '.world .world-skin');

// An element may be drawn again between leaving it and returning, so it is also known by what it says.
const known = element => ({
    element,
    id: element.id,
    tag: element.tagName,
    label: element.getAttribute('aria-label'),
    text: element.textContent.trim()
});

function find(within, was) {
    if (!was) {
        return null;
    }

    if (within.contains(was.element)) {
        return was.element;
    }

    return (was.id && document.getElementById(was.id))
        || [...within.querySelectorAll(was.tag)].find(e => e.getAttribute('aria-label') === was.label && e.textContent.trim() === was.text);
}

function settle(key, back) {
    const within = holder(key);
    if (!within) {
        return;
    }

    const was = place(key);
    if (key) {
        const detail = within.querySelector('.column-detail');
        const top = back ? was.top ?? 0 : 0;
        if (detail.scrollTop !== top) {
            // The browser sends the event of this scroll in the next frame, whatever is selected by then.
            settling = true;
            requestAnimationFrame(() => settling = false);
        }

        detail.scrollTop = top;
        // A selection made to talk to it has put the focus in the chat, where it stays.
        if (!document.activeElement?.closest('.bar-wrap')) {
            ((back && find(within, was.focus)) || within.querySelector(':scope > .back'))?.focus({ preventScroll: true });
        }
    } else if (!document.activeElement?.closest('.bar-wrap')) {
        (find(within, was.focus) || within.querySelector('[tabindex="0"]'))?.focus({ preventScroll: true });
    }
}

function moved() {
    const key = shown();
    if (key === at) {
        return;
    }

    at = key;
    const back = returning;
    returning = false;
    if (narrow.matches) {
        requestAnimationFrame(() => settle(key, back));
    }
}

const chat = () => document.querySelector('.bar-wrap[data-open], .bar-wrap.pinned');
const closeChat = () => document.querySelector('.bar-wrap [data-bar-close]')?.click();

/** What closes the thing lying over the page, the topmost first; null when nothing does. */
function over() {
    const dialog = [...document.querySelectorAll('.modal-backdrop')].at(-1);
    if (dialog) {
        return () => dialog.click();
    }

    const view = document.querySelector('.skins details[open]');
    if (view) {
        return () => view.open = false;
    }

    if (document.querySelector('.side[data-open]')) {
        return () => document.querySelector('[data-drawer-close]')?.click();
    }

    const machine = document.querySelector('.machine-backdrop');
    if (machine) {
        return () => machine.click();
    }

    return chat() ? closeChat : null;
}

/**
 * Asked by WorldFrame before a navigation: where it is the browser's Back or Forward and something lies over the
 * selection, closes that and says so, and the navigation is then refused.
 */
export function closeOver() {
    const close = stepped && narrow.matches ? over() : null;
    stepped = false;
    close?.();
    return !!close;
}

// What the person does next is not part of the step through history before it.
const acted = () => stepped = returning = false;

function listen() {
    window.addEventListener('popstate', () => stepped = returning = true);
    window.addEventListener('pointerdown', acted, true);
    window.addEventListener('keydown', acted, true);
    document.addEventListener('focusin', event => {
        if (holder(at)?.contains(event.target)) {
            place(at).focus = known(event.target);
        }
    }, true);
    document.addEventListener('scroll', event => {
        if (at && !settling && event.target.classList?.contains('column-detail')) {
            place(at).top = event.target.scrollTop;
        }
    }, true);
    // Pressing outside the chat closes it before the press arrives, so whether it was open is noted first.
    window.addEventListener('pointerdown', () => chatWasOpen = !!chat(), true);
    window.addEventListener('click', event => {
        const wasOpen = chatWasOpen;
        chatWasOpen = false;
        if (event.target.closest?.('.column > .back') && (wasOpen || chat())) {
            event.stopPropagation();
            event.preventDefault();
            closeChat();
        }
    }, true);
    narrow.addEventListener('change', () => {
        tell();
        // The focus is not left on what the new width hides.
        const active = document.activeElement;
        if (narrow.matches && shown() && active?.closest('.world-skin')) {
            document.querySelector('.column > .back')?.focus({ preventScroll: true });
        }
    });
    new MutationObserver(moved).observe(document.body, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-at', 'class'] });
}

const tell = () => owner?.invokeMethodAsync('Narrowed', narrow.matches).catch(() => { });

export function watch(frame) {
    if (!owner) {
        listen();
    }

    owner = frame;
    at = shown();
    tell();
}

export function back() {
    history.back();
}
