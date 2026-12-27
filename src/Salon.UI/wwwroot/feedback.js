// What giving feedback needs that markup cannot do: a key from anywhere opens its dialog, where the person was is read
// before the page moves on from it, closing the dialog gives the focus back there, and what is written there is kept
// in the browser as it is typed.

import { keptView } from './plane.js';

const started = new WeakMap();

// The browser holds one draft, whichever page it was begun on.
const DRAFT = 'salon feedback draft';

// The draft that storage would not take; undefined while storage holds the draft as it is.
let unkept;

// The most characters of each text, as FeedbackRules has them. One message of the page's connection has a size limit.
const LONG = 2000;
const TEXT = 500;
const SHORT = 200;

// The most characters of the words in one message to the server.
const PART = 4000;

// What holds, or stands for, words the person is writing. They are not recorded unless selected.
const BOXES = 'textarea, input, select, [contenteditable]:not([contenteditable="false"]), .bar-fake-box';

function cut(text, most) {
    if (!text) {
        return null;
    }

    if (text.length <= most) {
        return text;
    }

    // Not between the two halves of a character.
    const end = /[\uD800-\uDBFF]/.test(text[most - 2]) ? most - 2 : most - 1;
    return `${text.slice(0, end)}…`;
}

function words(element) {
    if (element.matches(BOXES)) {
        return '';
    }

    const copy = element.cloneNode(true);
    copy.querySelectorAll(BOXES).forEach((box) => box.remove());
    return copy.textContent.replace(/\s+/g, ' ').trim();
}

// What an element is called. Only a control is called by what it shows: of anything else that would be its contents.
function labelOf(element) {
    const named = (element.getAttribute('aria-labelledby') ?? '').split(/\s+/)
        .map((id) => id && document.getElementById(id))
        .filter((by) => by);
    return element.getAttribute('aria-label')
        || named.map(words).join(' ')
        || [...(element.labels ?? [])].map(words).join(' ')
        || element.getAttribute('alt')
        || (element.matches('button, a[href], summary, [role="button"], [role="link"]') ? words(element) : '');
}

function describe(element) {
    if (!element || element === document.body || element === document.documentElement) {
        return null;
    }

    return {
        tag: cut(element.localName, SHORT),
        id: cut(element.id, SHORT),
        role: cut(element.getAttribute('role'), SHORT),
        label: cut(labelOf(element), SHORT),
        classes: cut(element.getAttribute('class')?.trim(), SHORT),
    };
}

// What the pointer rests on, or what holds it that has something to be told by: a control rather than the words in it,
// and in a drawing the mark rather than its shapes.
function under() {
    const deepest = [...document.querySelectorAll(':hover')].at(-1);
    let at = deepest?.closest('button, a[href], summary, svg [role], svg [aria-label]') ?? deepest;
    while (at && !(at.id || at.classList.length || at.getAttribute('role') || at.getAttribute('aria-label')
        || at.matches('button, a[href], input, textarea, select, summary, label'))) {
        at = at.parentElement;
    }

    return at;
}

function selected() {
    const box = document.activeElement;
    // What is selected in a box is the box's own, and not the document's selection.
    if ((box instanceof HTMLTextAreaElement || box instanceof HTMLInputElement) && box.type !== 'password' && box.selectionStart !== box.selectionEnd) {
        return box.value.slice(box.selectionStart, box.selectionEnd);
    }

    const text = getSelection()?.toString();
    return text?.trim() ? text : null;
}

// A view is kept after the plane is left, so it is taken only while there is a plane.
function planeView() {
    const view = document.querySelector('.plane') ? keptView('salon.plane.view') : null;
    return view && { ...view, scene: cut(view.scene, TEXT) };
}

// From the base address, as the server words it, whatever path salon is served under.
function address() {
    const root = new URL('.', document.baseURI).href;
    return location.href.startsWith(root) ? `/${location.href.slice(root.length)}` : location.pathname + location.search;
}

/** Where the person is now. By the button the pointer is on the button, and a tip under it is not theirs. */
function read(byButton) {
    const shown = (selector) => document.querySelector(selector)?.checkVisibility() || null;
    const tip = document.getElementById('salon-tooltip');
    const column = document.querySelector('.column-detail');
    return {
        address: cut(address(), LONG),
        node: cut(document.querySelector('.world')?.getAttribute('data-at'), TEXT),
        selection: cut(selected(), LONG),
        focus: describe(document.activeElement),
        pointer: byButton ? null : describe(under()),
        tip: byButton || !tip || tip.hidden ? null : cut(tip.textContent, TEXT),
        byButton: byButton || null,
        barPanel: shown('.bar-panel'),
        machinePanel: shown('.machine-panel'),
        drawer: shown('.side[data-open]'),
        dialog: describe(document.querySelector('[aria-modal="true"]:not(.side)')),
        plane: planeView(),
        columnScroll: column?.checkVisibility() ? Math.round(column.scrollTop) : null,
        window: { width: innerWidth, height: innerHeight },
        scheme: matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light',
    };
}

function stored() {
    if (unkept !== undefined) {
        return unkept;
    }

    try {
        return JSON.parse(localStorage.getItem(DRAFT));
    } catch {
        // What cannot be read is no draft.
        return null;
    }
}

function put(draft) {
    try {
        if (draft) {
            localStorage.setItem(DRAFT, JSON.stringify(draft));
        } else {
            localStorage.removeItem(DRAFT);
        }

        unkept = undefined;
    } catch {
        unkept = draft;
    }
}

// The place the dialog lists and the one read at its opening are drawn on it and not called for, as data-dropped is.
// They are taken once for each new box, at an opening or a discard: what a press changes after that is done here, and
// may not have reached the server's drawing.
function listed(held, form) {
    const box = form.querySelector('textarea');
    if (box !== held.box) {
        held.box = box;
        held.at = JSON.parse(form.dataset.place);
        held.read = JSON.parse(form.dataset.read);
    }
}

// The words and kind are the dialog's own, since the server may not have heard them. Nothing written is no draft.
function save(held) {
    const form = document.querySelector('.feedback-form');
    if (!form) {
        return;
    }

    listed(held, form);
    const words = form.querySelector('textarea').value;
    put(words.trim() ? { kind: form.querySelector('[type="radio"]:checked')?.value, words, place: held.at } : null);
}

// The words go to the server in as many messages as they take, which arrive in order and ahead of a press that follows
// the typing. They are not bound by the framework, whose event carries a box's value twice in one message.
function inParts(words, send) {
    let at = 0;
    do {
        let end = Math.min(at + PART, words.length);
        // Not between the two halves of a character.
        if (end < words.length && /[\uD800-\uDBFF]/.test(words[end - 1])) {
            end--;
        }

        send(words.slice(at, end), at === 0, end === words.length);
        at = end;
    } while (at < words.length);
}

function tell(server, words) {
    inParts(words, (part, first, last) => server.invokeMethodAsync('Typed', part, first, last).catch(() => { }));
}

// The box of a piece in edit on /feedback has a hidden box beside it, which hands its words to the page a part at a
// time: '=' begins them and '+' goes on. This is heard wherever the script is loaded, with the page itself, since a
// call that had to ask for it could be lost with the connection, and Save would then store the words as they were.
addEventListener('input', (e) => {
    const box = e.target;
    const way = box instanceof HTMLTextAreaElement && box.closest('.feedback-edit')?.querySelector('[data-words]');
    if (way) {
        inParts(box.value, (part, first) => {
            way.value = (first ? '=' : '+') + part;
            way.dispatchEvent(new Event('change', { bubbles: true }));
        });
    }
}, true);

// What a press does to the drafted place is done here as well as by the server, which may not hear it. The press is
// noted in a hidden box, which lost.js hands to the server after a lost connection.
function change(held, button) {
    const what = button.dataset.change;
    const form = button.closest('.feedback-form');
    listed(held, form);
    held.at = what === 'here' ? held.read : { ...held.at, [what]: null };
    const noted = form.querySelector('[data-changes]');
    if (noted) {
        noted.value = `${noted.value} ${what}`.trim();
    }

    // The rows below one removed move up, so the buttons that leave the page are the bottom ones, as many as there are
    // rows removed and not yet drawn away. Escape is heard only while the focus is in the dialog, so it is moved from
    // one of them now, and not by the server: a notice of a lost connection gives the focus back to what had it, and by
    // then the row may be going.
    const buttons = [...button.closest('.feedback-place')?.querySelectorAll('[data-change]') ?? []];
    const staying = buttons.filter((one) => held.at[one.dataset.change] !== null).length;
    if (buttons.indexOf(button) >= staying) {
        form.querySelector('textarea').focus();
    }

    save(held);
}

export function start(button, feedback) {
    if (!button || started.has(button)) {
        return;
    }

    // pressed: read as the pointer went down on the button. place: the one of the click, until the server asks for it.
    // at: the place the dialog lists, which the draft keeps. read: the place read at its opening. box: whose they are.
    const held = { came: null, pressed: null, place: null, box: null, at: {}, read: null };
    const onButton = (e) => e.target instanceof Node && button.contains(e.target);
    // Matched by the key's place, since a layout or Alt can change what it types.
    held.key = (e) => {
        if (e.code !== 'KeyF' || !e.altKey || !e.shiftKey || e.ctrlKey || e.metaKey || document.querySelector('[aria-modal="true"]')) {
            return;
        }

        e.preventDefault();
        if (!e.repeat) {
            held.came = document.activeElement;
            feedback.invokeMethodAsync('OpenByKey', read(false)).catch(() => { });
        }
    };

    held.write = (e) => {
        if (e.target instanceof Element && e.target.closest('.feedback-form')) {
            save(held);
            if (e.type === 'input' && e.target.matches('textarea')) {
                tell(feedback, e.target.value);
            }
        }
    };

    // Read before the press moves the focus and closes what is open.
    held.press = (e) => {
        held.pressed = onButton(e) ? read(true) : null;
    };

    held.click = (e) => {
        if (onButton(e)) {
            // A click by Enter or Space counts no presses and had no pointer go down: what one left behind is old.
            held.place = (e.detail > 0 && held.pressed) || read(true);
            held.pressed = null;
        }

        const changing = e.target instanceof Element && e.target.closest('.feedback-form [data-change]');
        if (changing) {
            change(held, changing);
        }
    };

    // The component counts on the button the drafts stored or discarded: another count means this one is.
    held.dropped = new MutationObserver(() => put(null));
    held.dropped.observe(button, { attributeFilter: ['data-dropped'] });

    // On the window, on the way down: ahead of the listeners on the document, which close panels, hide tips and keep
    // keys to themselves.
    addEventListener('keydown', held.key, true);
    addEventListener('pointerdown', held.press, true);
    addEventListener('click', held.click, true);
    addEventListener('input', held.write, true);
    addEventListener('change', held.write, true);
    started.set(button, held);
}

/** The place of the button's last click, once. */
export function taken(button) {
    const held = started.get(button);
    if (!held) {
        return null;
    }

    const place = held.place;
    held.place = null;
    return place;
}

/**
 * The draft as JSON, in bytes. The server takes them as a stream, which is not held to the size of one message of the
 * page's connection.
 */
export function draft() {
    return new TextEncoder().encode(JSON.stringify(stored()));
}

/** Gives the focus to where the key was pressed, or to the button that opened the dialog. */
export function back(button) {
    const held = started.get(button);
    if (!held) {
        return;
    }

    // The server can ask before the dialog has left the page, while the focus is still in it.
    if (document.querySelector('.feedback-backdrop')) {
        requestAnimationFrame(() => back(button));
        return;
    }

    const came = held.came;
    held.came = null;
    // Not where the person has put the focus somewhere else meanwhile.
    if (document.activeElement !== null && document.activeElement !== document.body) {
        return;
    }

    if (!came?.isConnected) {
        button.focus();
        return;
    }

    came.focus();
    // The bar's panel closed as the focus left it: its stand-in opens it again and puts the focus in its box.
    if (document.activeElement !== came) {
        came.closest('.bar-wrap')?.querySelector('[data-bar-open]')?.focus();
    }
}

export function stop(button) {
    const held = button && started.get(button);
    if (!held) {
        return;
    }

    removeEventListener('keydown', held.key, true);
    removeEventListener('pointerdown', held.press, true);
    removeEventListener('click', held.click, true);
    removeEventListener('input', held.write, true);
    removeEventListener('change', held.write, true);
    held.dropped.disconnect();
    started.delete(button);
}
