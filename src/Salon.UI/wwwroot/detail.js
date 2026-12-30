// At 640 pixels and below the column is the whole page while it is open over a selection (salon.css). This keeps the
// focus and scroll of each selection for the way back, and lets Back leave a chat or a dialog before the selection.
//
// A chat and the Archive dialog have a history entry of their own over the screen's, so that Back has something of the
// page to leave, whatever is selected. The entry is a copy of the screen's, its place in the router's count included:
// the router must never hear of a step between the two, or it would take it for one that goes nowhere and load the
// page again.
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
const archive = () => document.querySelector('.archive-backdrop');

/** What closes the thing lying over the page, the topmost first; null when nothing does. */
function over() {
    const picture = document.querySelector('dialog.picture-dialog[open]');
    if (picture) {
        return () => picture.close();
    }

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

const push = history.pushState.bind(history);
const replace = history.replaceState.bind(history);
const marked = () => !!(history.state?.salonChat || history.state?.salonArchive);
// The mark of an entry says whose it is, as Forward onto a left one opens the chat again and never the dialog.
const mark = () => archive() ? { salonArchive: true } : { salonChat: true };
// An entry's place in the router's count. The entry a page was opened at has no state, which the router counts as 0
// and writes so when it replaces it.
const counted = state => state?._index ?? 0;
// Whether the current entry is a chat's or the dialog's, and the screen beneath it as last written.
let onEntry = false;
let beneath = null;
// The script's own step off such an entry: waited for, then under way. And the screen written while it is under way.
let leaving = 0;
let left = false;
let overtaking = null;
// Back has closed a chat or a dialog that the server has yet to take away.
let closing = false;

const screen = () => {
    const { salonChat, salonArchive, ...state } = history.state ?? {};
    return { state, url: location.href };
};

// A chat lies over a column or a skin only; the dialog is drawn by a skin and no other page.
const wanted = () => narrow.matches && (!!archive() || (!!document.querySelector('.world') && !!chat()));

/** Gives an open chat or dialog its entry, and takes the entry of a closed one away. */
function sync() {
    closing &&= !!(chat() || archive());
    if (wanted()) {
        clearTimeout(leaving);
        leaving = 0;
        if (!onEntry && !left && !closing) {
            beneath = screen();
            push({ ...history.state, ...mark() }, '');
            onEntry = true;
        } else if (onEntry && !left && marked() && !!history.state.salonArchive !== !!archive()) {
            // A chat's entry passes to the dialog that opens as the chat closes, and back.
            replace({ ...screen().state, ...mark() }, '', location.href);
        }
    } else if (onEntry && !leaving && !left) {
        // The press that closed it may also move the page, whose new entry then takes its place. So it is waited
        // for, as a step back under way could undo it.
        leaving = setTimeout(() => {
            leaving = 0;
            if (onEntry && !wanted()) {
                left = true;
                history.back();
            }
        }, 200);
    }
}

function stepBetween(event) {
    const own = left;
    const written = overtaking;
    left = false;
    overtaking = null;
    if (marked() === onEntry) {
        return;
    }

    // A step further than to the screen beneath, as from the list a long press on Back shows, is the router's.
    if (onEntry && counted(history.state) !== counted(beneath.state)) {
        onEntry = false;
        return;
    }

    event.stopImmediatePropagation();
    onEntry = !onEntry;
    if (onEntry) {
        // Forward to what was left. A chat is opened again; the dialog is not, so its entry is taken away.
        beneath = screen();
        if (history.state.salonArchive) {
            sync();
        } else if (!chat()) {
            document.querySelector('.bar-wrap [data-bar-open]')?.click();
            sync();
        }

        return;
    }

    replace(beneath.state, '', beneath.url);
    if (own) {
        if (written) {
            push(written.state, '', written.url);
        }

        sync();
        return;
    }

    const close = over();
    // It was closed already and its entry not yet taken away: the step is for the screen before.
    if (!close) {
        history.back();
        return;
    }

    // What keeps the entry: a chat or the dialog that is still there when what lay topmost is closed.
    const dialog = archive();
    const dialogStays = !!dialog && [...document.querySelectorAll('.modal-backdrop')].at(-1) !== dialog;
    const kept = close !== closeChat && (dialogStays || !!chat());
    closing = !kept;
    close();
    if (kept) {
        history.forward();
    }
}

/** Has the router's writes to the history go by a chat's or the dialog's entry. */
function guard() {
    history.pushState = (state, title, url) => {
        if (left) {
            // The step back under way lands beneath all the same, so the new screen is pushed again from there.
            replace(state, title, url);
            overtaking = screen();
        } else if (marked()) {
            // The page has moved on from beneath: the entry becomes the new screen's.
            onEntry = false;
            replace(state, title, url);
        } else {
            push(state, title, url);
        }

        queueMicrotask(sync);
    };
    history.replaceState = (state, title, url) => {
        if (!marked()) {
            replace(state, title, url);
            overtaking &&= screen();
            return;
        }

        const whose = history.state.salonArchive ? { salonArchive: true } : { salonChat: true };
        replace({ ...state, ...whose }, title, url);
        beneath = screen();
    };
    // Called by lost.js, whose listener is ahead of the router's.
    window.salonStep = stepBetween;
    // A page loaded again on a chat's or the dialog's entry has neither open.
    if (marked()) {
        onEntry = true;
        beneath = screen();
    }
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

// Whether the focus was last in the strip, which goes with the selection and takes the focus with it.
let inStrip = false;

function changed() {
    moved();
    sync();
    if (inStrip && !document.querySelector('.strip')) {
        inStrip = false;
        if (narrow.matches && !shown() && document.activeElement === document.body) {
            requestAnimationFrame(() => settle('', false));
        }
    }
}

function listen() {
    guard();
    window.addEventListener('popstate', () => stepped = returning = true);
    window.addEventListener('pointerdown', acted, true);
    window.addEventListener('keydown', acted, true);
    document.addEventListener('focusin', event => {
        inStrip = !!event.target.closest?.('.strip');
        // The strip's Back is not noted: what is gone is also known by what it says, and another "Back" says the same.
        if (!event.target.closest?.('.strip-back') && holder(at)?.contains(event.target)) {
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
        if (event.target.closest?.('.column > .back, .strip-back') && (wasOpen || chat())) {
            event.stopPropagation();
            event.preventDefault();
            closeChat();
        }
    }, true);
    narrow.addEventListener('change', () => {
        tell();
        sync();
        // The focus is not left on what the new width hides.
        const active = document.activeElement;
        if (narrow.matches && shown() && active?.closest('.world-skin')) {
            document.querySelector('.column > .back')?.focus({ preventScroll: true });
        }
    });
    new MutationObserver(changed).observe(document.body, { subtree: true, childList: true, attributes: true, attributeFilter: ['data-at', 'class', 'data-open'] });
}

const tell = () => owner?.invokeMethodAsync('Narrowed', narrow.matches).catch(() => { });

export function watch(frame) {
    if (!owner) {
        listen();
    }

    owner = frame;
    at = shown();
    tell();
    sync();
}

export function back() {
    history.back();
}
