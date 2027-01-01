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

// The button says nothing of where the person was: while it has the focus, theirs is what had it before.
function focused({ button, before }) {
    if (document.activeElement !== button) {
        return document.activeElement;
    }

    return before?.isConnected ? before : null;
}

/** Where the person is now. By the button the pointer is on the button, and a tip under it is not theirs. */
function read(held, byButton) {
    const shown = (selector) => document.querySelector(selector)?.checkVisibility() || null;
    const tip = document.getElementById('salon-tooltip');
    const column = document.querySelector('.column-detail');
    return {
        address: cut(address(), LONG),
        node: cut(document.querySelector('.world')?.getAttribute('data-at'), TEXT),
        selection: cut(selected(), LONG),
        focus: describe(focused(held)),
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

// A picture's most bytes and what its first bytes are, as FeedbackRules has them.
const BIG = 5 * 1024 * 1024;

function pictureType(bytes) {
    const has = (at, ...those) => those.every((one, i) => bytes[at + i] === one);
    return has(0, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A) ? 'image/png'
        : has(0, 0xFF, 0xD8, 0xFF) ? 'image/jpeg'
        : has(0, 0x52, 0x49, 0x46, 0x46) && has(8, 0x57, 0x45, 0x42, 0x50) ? 'image/webp'
        : null;
}

// The draft names its picture, whose bytes are kept in IndexedDB, and here as far as they have been had. So a draft
// shows no picture but the one it names.
let drafted = null;

// Files chosen, removals and dropped drafts take turns. accepted is the last turn that had its way, so that a file
// still being read for an earlier one is let go, and a file that is refused leaves an earlier one alone.
let turns = 0;
let accepted = 0;

// The files being read, each a promise of false where its file came to nothing. A send waits for them: those being
// read now, and those that were as Send was pressed.
const reading = new Set();
let sending = [];

// What was last started, for what the server asks without naming the button.
let current = null;

// The picture of the last pictured(), whose bytes attached() gives whatever another tab has done since.
let toSend = null;

// The id of the picture the dialog shows, its bytes drawn or still to come, or undefined. Another tab changes the draft
// without this one hearing of it, so what is stored may no longer name it.
const onShow = () => document.querySelector('.feedback-form [data-picture]')?.dataset.id;

// The object URL of the picture last shown, which outlives a dialog that is closed.
let url = null;

function unshow() {
    URL.revokeObjectURL(url);
    url = null;
}

function database(act) {
    return new Promise((resolve, reject) => {
        const opening = indexedDB.open('salon feedback', 1);
        opening.onupgradeneeded = () => opening.result.createObjectStore('picture');
        opening.onerror = () => reject(opening.error);
        opening.onsuccess = () => {
            const db = opening.result;
            try {
                const transaction = db.transaction('picture', 'readwrite');
                const request = act(transaction.objectStore('picture'));
                transaction.oncomplete = () => resolve(request.result);
                transaction.onabort = () => reject(transaction.error);
            } catch (e) {
                reject(e);
            } finally {
                // Once its transaction is over.
                db.close();
            }
        };
    });
}

// Where storage will not take or give it, the picture lasts until the page is reloaded.
const forget = () => database((store) => store.delete('draft')).catch(() => { });

// The draft's picture, or null. Its bytes are null where they could not be had.
async function load() {
    const id = stored()?.picture;
    if (!id) {
        return null;
    }

    if (drafted?.id !== id) {
        const wanted = drafted = { id, bytes: null, type: null };
        wanted.read = database((store) => store.get('draft')).then((kept) => {
            if (kept?.id === id) {
                [wanted.bytes, wanted.type] = [kept.bytes, kept.type];
            }
        }).catch(() => { });
    }

    const picture = drafted;
    await picture.read;
    return picture;
}

function say(what) {
    const said = document.querySelector('.feedback-form [data-picture-said]');
    if (said) {
        said.textContent = what;
        said.hidden = !what;
    }
}

// Whether there is a picture to ask for at the send, or a file that may become one, noted in a hidden box, so that a
// send without either needs no answer from the browser. lost.js raises input on the box after a lost connection, which
// hands it over again.
function note() {
    const box = document.querySelector('.feedback-form [data-pictured]');
    const value = reading.size || stored()?.picture || onShow() ? '1' : '';
    if (box && box.value !== value) {
        box.value = value;
        box.dispatchEvent(new Event('input', { bubbles: true }));
    }
}

// Draws the draft's picture in the dialog: the browser's own copy of it.
async function draw() {
    const id = stored()?.picture;
    const shown = document.querySelector('.feedback-form [data-picture]');
    if (!shown) {
        return;
    }

    const image = shown.querySelector('img');
    // There, with the button that removes it, before the bytes are.
    shown.hidden = !id;
    if (!id || shown.dataset.id !== id) {
        image.removeAttribute('src');
    }

    if (id) {
        shown.dataset.id = id;
    } else {
        delete shown.dataset.id;
    }

    note();

    if (!id) {
        unshow();
        return;
    }

    const picture = await load();
    if (!shown.isConnected || picture?.id !== stored()?.picture || image.hasAttribute('src')) {
        return;
    }

    if (!picture.bytes) {
        say('The picture was not kept. Attach it again.');
        return;
    }

    unshow();
    url = URL.createObjectURL(new Blob([picture.bytes], { type: picture.type }));
    image.src = url;
}

// Names the draft's picture, or with none takes the name away. Also after the dialog was closed on a file being read.
function name(held, id) {
    const draft = stored() ?? { kind: 'Friction', words: '', place: held.at };
    put({ ...draft, picture: id });
    save(held);
    draw();
}

// False where the file is refused or cannot be read. Of one that a later turn took the place of, nothing is said.
async function attach(held, file) {
    const turn = ++turns;
    const refuse = (why) => {
        if (turn < accepted) {
            return true;
        }

        say(why);
        return false;
    };
    say('');
    if (file.size > BIG) {
        return refuse('A picture may be at most 5 MB.');
    }

    try {
        const type = pictureType(new Uint8Array(await file.slice(0, 12).arrayBuffer()));
        if (!type) {
            return refuse('Only a PNG, JPEG or WebP picture is taken.');
        }

        const bytes = new Uint8Array(await file.arrayBuffer());
        if (turn < accepted) {
            return true;
        }

        accepted = turn;
        const id = Date.now().toString(36) + Math.random().toString(36).slice(2, 8);
        drafted = { id, bytes, type, read: Promise.resolve() };
        name(held, id);
        database((store) => store.put({ id, type, bytes }, 'draft')).catch(forget);
        return true;
    } catch {
        return refuse('The file could not be read.');
    }
}

function choose(held, file) {
    const one = attach(held, file).finally(() => {
        reading.delete(one);
        note();
    });
    reading.add(one);
    // Noted ahead of the reading's end, so that a send pressed meanwhile asks, and waits for it.
    note();
}

function unattach(held, form) {
    accepted = ++turns;
    drafted = null;
    say('');
    name(held, undefined);
    forget();
    // The button that had the focus is gone, and Escape is heard only while the focus is in the dialog.
    form.querySelector('[data-attach]').focus();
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

// The words and kind are the dialog's own, since the server may not have heard them. Nothing written, no area marked
// and no picture is no draft.
function save(held) {
    const form = document.querySelector('.feedback-form');
    if (!form) {
        return;
    }

    listed(held, form);
    const words = form.querySelector('textarea').value;
    const picture = stored()?.picture;
    put(words.trim() || held.at.area || picture
        ? { kind: form.querySelector('[type="radio"]:checked')?.value, words, place: held.at, picture }
        : null);
}

// The most elements of a marked area and the most characters of all their texts, as FeedbackRules has them.
const ELEMENTS = 40;
const ALL = 8000;

// What is one element of an area, whatever is inside it.
const WHOLE = `${BOXES}, button, a[href], summary, [role="button"], [role="link"], [role="checkbox"], [role="radio"], [role="switch"],
    [role="tab"], [role="menuitem"], [role="menuitemcheckbox"], [role="menuitemradio"], [role="option"], [role="slider"],
    [role="img"], img, video, canvas, svg .mark, svg text, svg:not(.plane-svg):not(:has(.mark, text, [role]))`;

// Never taken, and covering nothing: the marking's own, the dialog and the tip.
const OWN = '.marking, .feedback-backdrop, #salon-tooltip';

const VISIBLE = { visibilityProperty: true, opacityProperty: true, checkVisibilityCSS: true, checkOpacity: true };

// What of the element is in the window and in everything that clips it, or null. One pixel is what is hidden from
// sight and left to a screen reader.
function visiblePart(element) {
    const box = element.getBoundingClientRect();
    let [left, top, right, bottom] = [Math.max(box.left, 0), Math.max(box.top, 0), Math.min(box.right, innerWidth), Math.min(box.bottom, innerHeight)];
    let position = getComputedStyle(element).position;
    for (let at = element.parentElement; at && at !== document.body && at !== document.documentElement; at = at.parentElement) {
        const style = getComputedStyle(at);
        const holds = style.transform !== 'none';
        // What is taken out of the flow is not clipped by what does not hold it.
        if ((position === 'fixed' && !holds) || (position === 'absolute' && style.position === 'static' && !holds)) {
            continue;
        }

        position = style.position;
        const clip = at.getBoundingClientRect();
        if (style.overflowX !== 'visible') {
            [left, right] = [Math.max(left, clip.left), Math.min(right, clip.right)];
        }

        if (style.overflowY !== 'visible') {
            [top, bottom] = [Math.max(top, clip.top), Math.min(bottom, clip.bottom)];
        }
    }

    const [width, height] = [right - left, bottom - top];
    // A straight line of a drawing has no width or no height.
    const least = element instanceof SVGGeometryElement ? 0 : 1;
    return width < least || height < least || (width <= 1 && height <= 1) ? null : { left, top, right, bottom };
}

// Whether what lies over a point hides what is under it: not where it can be seen through.
function paints(element) {
    if (element.matches('img, video, canvas')) {
        return true;
    }

    const style = getComputedStyle(element);
    const opaque = (colour) => colour !== 'none'
        && Number(colour.match(/\/\s*([\d.]+)\)$/)?.[1] ?? colour.match(/^rgba\(.*,\s*([\d.]+)\)$/)?.[1] ?? 1) >= 0.9;
    return element instanceof SVGGeometryElement
        ? opaque(style.fill) && style.fillOpacity >= 0.9
        : style.backgroundImage !== 'none' || opaque(style.backgroundColor);
}

function covered(element, x, y) {
    for (const hit of document.elementsFromPoint(x, y)) {
        if (element.contains(hit) || hit.contains(element)) {
            return false;
        }

        // In one drawing what comes first is painted beneath, although it is met here where the element has a gap.
        const beneath = hit.ownerSVGElement && hit.ownerSVGElement === element.ownerSVGElement
            && element.compareDocumentPosition(hit) & Node.DOCUMENT_POSITION_PRECEDING;
        if (!beneath && !hit.closest(OWN) && hit.checkVisibility(VISIBLE) && paints(hit)) {
            return true;
        }
    }

    return false;
}

// Whether the element shows something of its own, and is not part of something that is one element.
function counts(element) {
    return !element.closest(OWN) && !element.parentElement?.closest(WHOLE)
        && (element.matches(WHOLE) || [...element.childNodes].some((node) => node.nodeType === Node.TEXT_NODE && node.nodeValue.trim()));
}

function inside(element, rect) {
    const part = element.checkVisibility(VISIBLE) && visiblePart(element);
    if (!part) {
        return false;
    }

    const [x, y] = [(part.left + part.right) / 2, (part.top + part.bottom) / 2];
    return x >= rect.x && x <= rect.x + rect.width && y >= rect.y && y <= rect.y + rect.height && !covered(element, x, y);
}

// The innermost element that counts under a point, as with a small rectangle in a long paragraph.
function at(x, y) {
    for (const hit of document.elementsFromPoint(x, y)) {
        if (hit.closest(OWN)) {
            continue;
        }

        let found = hit;
        while (found && found !== document.body && !counts(found)) {
            found = found.parentElement;
        }

        if (found && found !== document.body && found !== document.documentElement && found.checkVisibility(VISIBLE)) {
            return found;
        }

        if (paints(hit)) {
            break;
        }
    }

    return null;
}

function seen(element) {
    if (element.matches(BOXES)) {
        return '';
    }

    const texts = document.createTreeWalker(element, NodeFilter.SHOW_TEXT);
    let text = '';
    let last = null;
    for (let node = texts.nextNode(); node; node = texts.nextNode()) {
        const holder = node.parentElement;
        if (!node.nodeValue.trim()) {
            text += ' ';
        } else if (!holder.closest(BOXES) && holder.checkVisibility(VISIBLE) && visiblePart(holder)) {
            const apart = holder !== last && !getComputedStyle(holder).display.startsWith('inline');
            text += (apart ? ' ' : '') + node.nodeValue;
            last = holder;
        }
    }

    return text.replace(/\s+/g, ' ').trim();
}

const ADDRESS = /\b[A-Z0-9]{3}-[A-Z]{2}-[1-9]\d*(?:[a-z][a-z0-9]*(?:\.\d+)?)?(?:\/[\w-]+)*/g;

// The one address among the texts, or null: of two, neither is known to be the element's.
function only(texts) {
    const found = new Set(texts);
    return found.size === 1 ? [...found][0] : null;
}

function shortcode(element) {
    // On the plane, only what the thing says of itself. A mark's tip has its address for a title; its state, after
    // the first comma of its name, may name others.
    if (element.closest('.plane') || element.matches('svg .mark')) {
        const tip = element.getAttribute('data-tip') ?? '';
        return tip.match(ADDRESS)?.[0] === tip && tip ? tip
            : only(`${element.getAttribute('aria-label')?.split(', ')[0] ?? ''} ${seen(element)}`.match(ADDRESS) ?? []);
    }

    for (let near = element; near && near !== document.body && near !== document.documentElement; near = near.parentElement) {
        const badges = [...near.matches('code.address') ? [near] : near.querySelectorAll('code.address')]
            // A text only mentions the addresses in it: such a badge names nothing but itself and its link.
            .filter((badge) => badge.checkVisibility(VISIBLE)
                && (badge === element || badge.closest('.work-link') === element || !badge.closest('.markdown')));
        if (badges.length) {
            // A badge in a text may show a short form.
            return only(badges.map((badge) => badge.dataset.address ?? badge.textContent.trim()));
        }

        // The page's frame is no thing around an element: what else it holds is not the element's.
        if (near.matches('header.top, main, aside')) {
            break;
        }
    }

    return null;
}

// What the rectangle covers, within the bounds, or null where that is nothing.
function covering(rect) {
    const root = document.documentElement;
    // Hit testing passes over what is inert or takes no pointer, which is seen all the same.
    const inert = [...document.querySelectorAll('[inert]')];
    inert.forEach((element) => { element.inert = false; });
    root.setAttribute('data-measuring', '');
    try {
        let found = [...document.body.querySelectorAll('*')].filter((element) => {
            const box = element.getBoundingClientRect();
            return box.left <= rect.x + rect.width && box.right >= rect.x && box.top <= rect.y + rect.height && box.bottom >= rect.y
                && counts(element) && inside(element, rect);
        });
        if (!found.length) {
            found = [at(rect.x + rect.width / 2, rect.y + rect.height / 2)].filter((element) => element);
        }

        // New for each marking, so that a removal noted before this one finds nothing in it.
        const stamp = Date.now().toString(36) + Math.random().toString(36).slice(2, 8);
        const elements = [];
        let characters = 0;
        for (const element of found.slice(0, ELEMENTS)) {
            const record = { shortcode: cut(shortcode(element), SHORT), text: cut(seen(element), SHORT), ...describe(element) };
            characters += Object.values(record).reduce((sum, text) => sum + (text?.length ?? 0), 0);
            if (characters > ALL) {
                break;
            }

            elements.push({ ...record, key: `${stamp}-${elements.length}` });
        }

        return elements.length ? { elements, leftOut: found.length - elements.length } : null;
    } finally {
        root.removeAttribute('data-measuring');
        inert.forEach((element) => { element.inert = true; });
    }
}

// The area goes to the server by a hidden box, a part at a time: '=' begins it, '+' goes on and '!' ends it.
function hand(way, area) {
    const tell = (value) => {
        way.value = value;
        way.dispatchEvent(new Event('change', { bubbles: true }));
    };
    inParts(JSON.stringify(area), (part, first) => tell((first ? '=' : '+') + part));
    tell('!');
}

// The marking under way, which keys and presses belong to; null where there is none.
let marking = null;

// How far an arrow moves or sizes the rectangle, and the least a pointer moves before it draws.
const STEP = 16;
const DRAWS = 5;

/**
 * Hides the dialog, which keeps what it holds, and lets the person draw a rectangle over the page. What it covers
 * replaces the draft's area; Escape leaves that as it was. The server is not asked.
 */
function mark(held, form) {
    const root = document.documentElement;
    const overlay = document.createElement('div');
    overlay.className = 'marking';
    overlay.tabIndex = -1;
    // So that a screen reader passes the arrows on.
    overlay.setAttribute('role', 'application');
    overlay.setAttribute('aria-label', 'Mark area');
    overlay.setAttribute('aria-describedby', 'marking-keys');
    overlay.innerHTML = '<div class="marking-box"></div><p class="marking-keys" id="marking-keys">Drag, or use the keys: '
        + 'arrows move, Shift and arrows size, Enter accepts, Escape cancels.</p>';
    const shape = overlay.firstElementChild;

    const within = (value, least, most) => Math.min(Math.max(value, least), most);
    const box = { width: Math.min(320, innerWidth), height: Math.min(160, innerHeight) };
    box.x = (innerWidth - box.width) / 2;
    box.y = (innerHeight - box.height) / 2;
    const draw = (rect) => Object.assign(shape.style, {
        left: `${rect.x}px`, top: `${rect.y}px`, width: `${rect.width}px`, height: `${rect.height}px`,
    });
    const fit = () => {
        box.width = Math.min(box.width, innerWidth);
        box.height = Math.min(box.height, innerHeight);
        box.x = within(box.x, 0, innerWidth - box.width);
        box.y = within(box.y, 0, innerHeight - box.height);
        draw(box);
    };

    // The pointer that is down, where it went down and whether it has drawn.
    let from = null;
    const drawn = (e) => {
        const [x, y] = [within(e.clientX, 0, innerWidth), within(e.clientY, 0, innerHeight)];
        return { x: Math.min(from.x, x), y: Math.min(from.y, y), width: Math.abs(x - from.x), height: Math.abs(y - from.y) };
    };

    const end = () => {
        listen(removeEventListener);
        gone.disconnect();
        marking = null;
        overlay.remove();
        root.removeAttribute('data-marking');
        form.querySelector('[data-mark]')?.focus();
    };
    const accept = (rect) => {
        const area = covering(rect);
        end();
        if (form.isConnected) {
            listed(held, form);
            held.at = { ...held.at, area };
            save(held);
            hand(form.querySelector('[data-area]'), area);
        }
    };

    const arrows = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] };
    const key = (e) => {
        const way = arrows[e.key];
        if (way) {
            if (e.shiftKey) {
                box.width = within(box.width + way[0] * STEP, STEP, innerWidth - box.x);
                box.height = within(box.height + way[1] * STEP, STEP, innerHeight - box.y);
            } else {
                box.x += way[0] * STEP;
                box.y += way[1] * STEP;
            }

            fit();
        }

        if (e.key === 'Enter' && !e.repeat && !e.isComposing) {
            accept(box);
        } else if (e.key === 'Escape') {
            end();
        }
    };

    const press = {
        pointerdown: (e) => {
            if (e.isPrimary && e.button === 0) {
                from = { id: e.pointerId, x: e.clientX, y: e.clientY, draws: false };
                overlay.setPointerCapture(e.pointerId);
            }
        },
        pointermove: (e) => {
            if (from?.id === e.pointerId && (from.draws ||= Math.hypot(e.clientX - from.x, e.clientY - from.y) >= DRAWS)) {
                draw(drawn(e));
            }
        },
        pointerup: (e) => {
            if (from?.id !== e.pointerId) {
                return;
            }

            if (from.draws) {
                const rect = drawn(e);
                // After the click that ends this press, which would else reach what is beneath.
                setTimeout(() => accept(rect));
            }

            from = null;
        },
        pointercancel: () => {
            from = null;
            draw(box);
        },
    };

    // On the window, on the way down, and going no further: nothing of the page hears a key or a press meant for the
    // marking. The notice of a lost connection (lost.js) listens ahead of this, and keeps the keys while it is up.
    const types = ['keydown', 'keyup', 'keypress', 'pointerdown', 'pointermove', 'pointerup', 'pointercancel',
        'mousedown', 'mouseup', 'click', 'dblclick', 'auxclick', 'contextmenu', 'wheel', 'focusin'];
    const heard = (e) => {
        // The backdrop is hidden, so no pointer clicks it: this is Back closing what lies over the page (detail.js).
        if (e.type === 'click' && e.target === form.parentElement) {
            e.stopImmediatePropagation();
            end();
            return;
        }

        const keyed = e.type.startsWith('key');
        if (!keyed && !(e.target instanceof Node && overlay.contains(e.target))) {
            return;
        }

        e.stopImmediatePropagation();
        // Tab, Space and the like would move the focus or scroll. The browser's own chords are left to it.
        if (keyed ? !e.ctrlKey && !e.metaKey && !/^F\d+$/.test(e.key) : e.cancelable) {
            e.preventDefault();
        }

        if (e.type === 'keydown') {
            key(e);
        } else {
            press[e.type]?.(e);
        }
    };
    const listen = (change) => {
        types.forEach((type) => change(type, heard, { capture: true, passive: false }));
        change('resize', fit);
    };

    // The overlay takes every press, so it does not outlive the dialog it was opened from.
    const gone = new MutationObserver(() => {
        if (!form.isConnected) {
            end();
        }
    });
    gone.observe(document.body, { childList: true, subtree: true });

    document.body.append(overlay);
    fit();
    listen(addEventListener);
    marking = { held, end };
    overlay.focus({ preventScroll: true });
    root.setAttribute('data-marking', '');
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

// An element of the area is named by its key, after this.
const ELEMENT = 'area:';

function without(place, what) {
    if (!what.startsWith(ELEMENT)) {
        return { ...place, [what]: null };
    }

    const elements = place.area?.elements.filter((element) => ELEMENT + element.key !== what) ?? [];
    return { ...place, area: elements.length ? { ...place.area, elements } : null };
}

function holds(place, what) {
    return what.startsWith(ELEMENT)
        ? !!place.area?.elements.some((element) => ELEMENT + element.key === what)
        : place[what] !== null;
}

// What a press does to the drafted place is done here as well as by the server, which may not hear it. The press is
// noted in a hidden box, which lost.js hands to the server after a lost connection.
function change(held, button) {
    const what = button.dataset.change;
    const form = button.closest('.feedback-form');
    listed(held, form);
    held.at = what === 'here' ? { ...held.read, area: held.at.area } : without(held.at, what);
    const noted = form.querySelector('[data-changes]');
    if (noted) {
        noted.value = `${noted.value} ${what}`.trim();
    }

    // The rows below one removed move up, so the buttons that leave the page are the bottom ones, as many as there are
    // rows removed and not yet drawn away. Escape is heard only while the focus is in the dialog, so it is moved from
    // one of them now, and not by the server: a notice of a lost connection gives the focus back to what had it, and by
    // then the row may be going.
    const buttons = [...button.closest('.feedback-place')?.querySelectorAll('[data-change]') ?? []];
    const staying = buttons.filter((one) => holds(held.at, one.dataset.change)).length;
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
    // before: what gave the button the focus it has.
    const held = { button, before: null, came: null, pressed: null, place: null, box: null, at: {}, read: null };
    const onButton = (e) => e.target instanceof Node && button.contains(e.target);
    // Matched by the key's place, since a layout or Alt can change what it types.
    held.key = (e) => {
        if (marking || e.code !== 'KeyF' || !e.altKey || !e.shiftKey || e.ctrlKey || e.metaKey || document.querySelector('[aria-modal="true"]')) {
            return;
        }

        e.preventDefault();
        if (!e.repeat) {
            held.came = document.activeElement;
            feedback.invokeMethodAsync('OpenByKey', read(held, false)).catch(() => { });
        }
    };

    held.write = (e) => {
        if (e.target instanceof Element && e.target.closest('.feedback-form')) {
            save(held);
            if (e.type === 'input' && e.target.matches('textarea')) {
                tell(feedback, e.target.value);
            }

            // lost.js raises input here after a lost connection, over which an area may not have arrived.
            if (e.type === 'input' && e.target.matches('[data-area]')) {
                hand(e.target, held.at.area ?? null);
            }
        }
    };

    // Heard as the focus leaves an element. Where the window loses the focus, the button keeps it and nothing changes.
    held.moved = (e) => {
        if (e.relatedTarget === button) {
            held.before = e.target.closest('.feedback-backdrop') ? null : e.target;
        } else if (e.target === button && document.activeElement !== button) {
            held.before = null;
        }
    };

    // Read before the press moves the focus and closes what is open.
    held.press = (e) => {
        held.pressed = onButton(e) ? read(held, true) : null;
    };

    held.click = (e) => {
        if (onButton(e)) {
            // A click by Enter or Space counts no presses and had no pointer go down: what one left behind is old.
            held.place = (e.detail > 0 && held.pressed) || read(held, true);
            held.pressed = null;
        }

        const changing = e.target instanceof Element && e.target.closest('.feedback-form [data-change]');
        if (changing) {
            change(held, changing);
        }

        const marks = e.target instanceof Element && e.target.closest('.feedback-form [data-mark]');
        if (marks) {
            mark(held, marks.closest('.feedback-form'));
        }

        const attaches = e.target instanceof Element && e.target.closest('.feedback-form [data-attach]');
        if (attaches) {
            attaches.closest('.feedback-form').querySelector('[data-file]').click();
        }

        const unattaches = e.target instanceof Element && e.target.closest('.feedback-form [data-unattach]');
        if (unattaches) {
            unattach(held, unattaches.closest('.feedback-form'));
        }
    };

    held.file = (e) => {
        if (e.target instanceof HTMLInputElement && e.target.matches('.feedback-form [data-file]') && e.target.files[0]) {
            choose(held, e.target.files[0]);
            // So that the same file chosen again is heard.
            e.target.value = '';
        }
    };

    // A paste with plain text stays a paste of text, also where it holds a picture too.
    held.paste = (e) => {
        const form = e.target instanceof Element && e.target.closest('.feedback-form');
        const data = e.clipboardData;
        // While a send is under way the box takes nothing.
        if (!form || !data || data.types.includes('text/plain') || form.querySelector('textarea').readOnly) {
            return;
        }

        const files = [...data.files];
        const file = files.find((one) => one.type.startsWith('image/')) ?? files[0];
        if (file) {
            e.preventDefault();
            choose(held, file);
        }
    };

    // Ahead of the server, which asks for the picture only later, when a reading may have ended.
    held.send = (e) => {
        if (e.target instanceof Element && e.target.matches('.feedback-form')) {
            sending = [...reading];
        }
    };

    // The component counts on the button the drafts stored or discarded: another count means this one is.
    held.dropped = new MutationObserver(() => {
        accepted = ++turns;
        drafted = null;
        put(null);
        forget();
        say('');
        unshow();
        draw();
    });
    held.dropped.observe(button, { attributeFilter: ['data-dropped'] });

    // On the window, on the way down: ahead of the listeners on the document, which close panels, hide tips and keep
    // keys to themselves.
    addEventListener('keydown', held.key, true);
    addEventListener('focusout', held.moved, true);
    addEventListener('pointerdown', held.press, true);
    addEventListener('click', held.click, true);
    addEventListener('input', held.write, true);
    addEventListener('change', held.write, true);
    addEventListener('change', held.file, true);
    addEventListener('paste', held.paste, true);
    addEventListener('submit', held.send, true);
    started.set(button, held);
    current = held;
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

/** Draws the draft's picture in the dialog just opened. */
export function show() {
    draw();
}

/**
 * Whether the draft has a picture to send, once the files chosen are read. Throws where the person may not have seen
 * that the draft lacks the picture they sent: a file that came to nothing, bytes that were not kept, or a picture shown
 * that another tab has removed or changed.
 */
export async function pictured() {
    const waited = [...sending, ...reading];
    sending = [];
    if ((await Promise.all(waited)).includes(false)) {
        throw new Error('The file was not attached.');
    }

    const shown = onShow();
    if (shown && shown !== stored()?.picture) {
        // This dialog's words, kind and place are written over what the other tab left, with the picture it left.
        save(current);
        draw();
        say(`The picture was ${stored()?.picture ? 'changed' : 'removed'} in another tab.`);
        throw new Error('The picture shown is not the draft\'s.');
    }

    const picture = await load();
    if (picture && !picture.bytes) {
        // This send is refused, so the person is told before a piece is stored without it.
        put({ ...stored(), picture: undefined });
        draw();
        say('The picture was not kept. Attach it again.');
        throw new Error('The picture was not kept.');
    }

    toSend = picture;
    return !!picture;
}

/** The picture to send in bytes, which the server takes as a stream. Asked only where pictured() told of one. */
export function attached() {
    return toSend.bytes;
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

    if (marking?.held === held) {
        marking.end();
    }

    removeEventListener('keydown', held.key, true);
    removeEventListener('focusout', held.moved, true);
    removeEventListener('pointerdown', held.press, true);
    removeEventListener('click', held.click, true);
    removeEventListener('input', held.write, true);
    removeEventListener('change', held.write, true);
    removeEventListener('change', held.file, true);
    removeEventListener('paste', held.paste, true);
    removeEventListener('submit', held.send, true);
    held.dropped.disconnect();
    started.delete(button);
}
