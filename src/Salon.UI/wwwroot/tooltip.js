// Hints. An element carries its hint as data-tip, with data-tip-rows where it is a title with rows, as Tip.cs writes
// them. One set of listeners on the document reads them, so showing a tip never waits on the server. One tip at a
// time, shown after a short delay on hover and at once on keyboard focus, and it never takes focus or catches a click.

const HOVER_DELAY = 450;
const PRESS_DELAY = 500;
const GAP = 8;
const EDGE = 6;

let tip = null;
let target = null;
let timer = 0;
let longPressed = false;
let pressed = false;
let listening = false;
// Whether the shown tip has been taken along through a scroll, and where the pointer was last moved to.
let carried = false;
let pointer = '';

// What a shown tip says may change under it, or go.
const watcher = new MutationObserver(() => textOf(target) ? fill() : hide());

function holder(node) {
    return node instanceof Element ? node.closest('[data-tip]') : null;
}

function textOf(element) {
    return element && (element.getAttribute('data-tip') ?? '').trim();
}

// Rows that cannot be read are left out, and the title still shows.
function rowsOf(element) {
    try {
        const rows = JSON.parse(element.getAttribute('data-tip-rows') ?? '[]');
        return Array.isArray(rows)
            ? rows.filter(row => Array.isArray(row) && row.length === 2 && row.every(part => typeof part === 'string'))
            : [];
    } catch {
        return [];
    }
}

function piece(tag, name, ...children) {
    const made = document.createElement(tag);
    made.className = name;
    made.append(...children);
    return made;
}

// The punctuation is heard and not seen: without it a title and its rows are read as one run of words.
function draw(title, rows) {
    if (!rows.length) {
        tip.textContent = title;
        return;
    }

    const pause = text => piece('span', 'tooltip-said', text);
    tip.replaceChildren(
        piece('div', 'tooltip-title', title, pause('. ')),
        ...rows.map(([name, value], at) => piece('div', 'tooltip-row',
            piece('span', 'tooltip-name', name), pause(': '),
            piece('span', 'tooltip-value', value), pause(at < rows.length - 1 ? '. ' : ''))));
}

function place() {
    if (!tip || !target) {
        return;
    }

    const at = target.getBoundingClientRect();
    tip.style.left = '0px';
    tip.style.top = '0px';
    const box = tip.getBoundingClientRect();
    const width = document.documentElement.clientWidth;
    const height = document.documentElement.clientHeight;

    let top = at.bottom + GAP;
    let side = 'below';
    if (top + box.height > height - EDGE && at.top - GAP - box.height >= EDGE) {
        top = at.top - GAP - box.height;
        side = 'above';
    }

    top = Math.max(EDGE, Math.min(top, height - box.height - EDGE));
    const left = Math.max(EDGE, Math.min(at.left + at.width / 2 - box.width / 2, width - box.width - EDGE));
    tip.style.left = `${Math.round(left)}px`;
    tip.style.top = `${Math.round(top)}px`;
    tip.setAttribute('data-side', side);
}

const flat = (text) => (text ?? '').replace(/\s+/g, ' ').trim();

function describersOf(element) {
    return (element.getAttribute('aria-describedby') ?? '').split(/\s+/).filter(id => id);
}

function undescribe(element) {
    const ids = describersOf(element);
    if (!ids.includes(tip?.id)) {
        return;
    }

    const rest = ids.filter(id => id !== tip.id);
    if (rest.length) {
        element.setAttribute('aria-describedby', rest.join(' '));
    } else {
        element.removeAttribute('aria-describedby');
    }
}

// An element whose aria-label or description says the same already has the words: it is not told twice.
function describe(element) {
    undescribe(element);
    const words = flat(tip.textContent);
    const ids = describersOf(element);
    const told = flat(element.getAttribute('aria-label')) === words
        || ids.some(id => flat(document.getElementById(id)?.textContent) === words);
    if (!told) {
        element.setAttribute('aria-describedby', [...ids, tip.id].join(' '));
    }
}

function fill() {
    draw(textOf(target), rowsOf(target));
    place();
    describe(target);
}

function reveal(element) {
    if (!tip || !element || !textOf(element)) {
        return;
    }

    if (target && target !== element) {
        hide();
    }

    window.clearTimeout(timer);
    target = element;
    fill();
    tip.hidden = false;
    place();
    watcher.disconnect();
    watcher.observe(element, { attributeFilter: ['data-tip', 'data-tip-rows', 'aria-label'] });
}

function hide() {
    window.clearTimeout(timer);
    timer = 0;
    pressed = false;
    carried = false;
    watcher.disconnect();
    if (target) {
        undescribe(target);
        target = null;
    }

    if (tip) {
        tip.hidden = true;
        tip.textContent = '';
    }
}

function later(element, delay) {
    window.clearTimeout(timer);
    if (!textOf(element)) {
        return;
    }

    timer = window.setTimeout(() => {
        const byPress = pressed;
        reveal(element);
        longPressed = byPress;
        pressed = byPress;
    }, delay);
}

const spot = (e) => `${e.clientX},${e.clientY}`;

const move = (e) => {
    pointer = spot(e);
};

// What a resting pointer meets or leaves as a focus's scroll moves the page under it is not hovered, and takes nothing
// from the focus's tip. The browser may say so before it says it scrolled. It says so before it says a pointer moved,
// so a real move has another spot.
const unmoved = (e) => (settling || carried) && spot(e) === pointer;

const over = (e) => {
    // A pointer that is dragging something, or has a button down, is not resting on what it passes.
    if (e.pointerType === 'touch' || e.buttons || unmoved(e)) {
        return;
    }

    const element = holder(e.target);
    if (element && element !== target) {
        later(element, HOVER_DELAY);
    }
};

const out = (e) => {
    if (e.pointerType === 'touch' || unmoved(e)) {
        return;
    }

    const element = holder(e.target);
    if (element && !(e.relatedTarget instanceof Node && element.contains(e.relatedTarget))) {
        hide();
    }
};

// An element that names the one that stands for its focus, as the plane does, shows that one's tip.
const standing = new MutationObserver(() => follow());
let owner = null;
let byKey = false;

function follow() {
    const next = owner?.hasAttribute('aria-activedescendant') ? document.getElementById(owner.getAttribute('aria-activedescendant')) : null;
    if (next && byKey && textOf(next)) {
        reveal(next);
    } else {
        hide();
    }
}

function release() {
    standing.disconnect();
    owner = null;
}

// The browser scrolls what takes the focus into view only after focusin, and says so at its next rendering, before
// that frame's callbacks. A scroll heard before the second such callback is taken for the focus's own. Time ends the
// wait, not an event: a dragged scroll bar may send the page none.
let settling = 0;

function unsettle() {
    window.cancelAnimationFrame(settling);
    settling = 0;
}

function settle() {
    unsettle();
    settling = window.requestAnimationFrame(() => settling = window.requestAnimationFrame(unsettle));
}

const focus = (e) => {
    if (e.target instanceof Element && e.target.hasAttribute('aria-activedescendant')) {
        if (e.target !== owner) {
            release();
            owner = e.target;
            standing.observe(owner, { attributeFilter: ['aria-activedescendant'] });
        }

        byKey = e.target.matches(':focus-visible');
        follow();
        if (target) {
            settle();
        }

        return;
    }

    const element = holder(e.target);
    if (!element) {
        return;
    }

    // A focus that a press brought is not a keyboard focus: the click will hide it.
    if (element.matches(':focus-visible')) {
        reveal(element);
        if (target === element) {
            settle();
        }
    }
};

const blur = (e) => {
    if (e.target === owner) {
        release();
        hide();
    } else if (holder(e.target)) {
        hide();
    }
};

// A view that moves under a resting pointer leaves the tip where nothing is.
const wheel = () => {
    if (target || timer) {
        hide();
    }
};

const down = (e) => {
    unsettle();
    byKey = false;
    longPressed = false;
    if (e.pointerType === 'touch') {
        const element = holder(e.target);
        if (element && element === target) {
            return;
        }

        hide();
        if (element) {
            later(element, PRESS_DELAY);
            pressed = true;
        }

        return;
    }

    hide();
};

const lift = (e) => {
    if (e.pointerType === 'touch' && pressed && !target) {
        window.clearTimeout(timer);
        pressed = false;
    }
};

const click = (e) => {
    // The release that ends a long press is not a click that dismisses what it showed.
    if (longPressed) {
        longPressed = false;
        return;
    }

    hide();
};

const key = (e) => {
    unsettle();
    byKey = true;
    if (e.key === 'Escape' && (target || timer)) {
        hide();
    }
};

// A scroll the focus made takes the tip along with its element; any other leaves it behind.
const scroll = () => {
    if (settling && target) {
        carried = true;
        place();
    } else {
        hide();
    }
};

const contextmenu = (e) => {
    if (pressed || target) {
        // A long press on touch opens the browser's menu on some devices: the tip is the long press's answer.
        if (e.pointerType === 'touch' || e.sourceCapabilities?.firesTouchEvents) {
            e.preventDefault();
        }
    }
};

const listeners = [
    ['pointerover', over, true],
    ['pointerout', out, true],
    ['pointermove', move, true],
    ['focusin', focus, true],
    ['focusout', blur, true],
    ['pointerdown', down, true],
    ['pointerup', lift, true],
    ['pointercancel', lift, true],
    ['click', click, true],
    ['keydown', key, true],
    ['wheel', wheel, true],
    ['scroll', scroll, true],
    ['contextmenu', contextmenu, true],
    ['resize', hide, false],
];

export function start(element) {
    if (!element) {
        return;
    }

    if (listening) {
        stop();
    }

    tip = element;
    for (const [name, handler, capture] of listeners) {
        (name === 'resize' ? window : document).addEventListener(name, handler, capture);
    }

    listening = true;
}

export function stop() {
    release();
    unsettle();
    hide();
    for (const [name, handler, capture] of listeners) {
        (name === 'resize' ? window : document).removeEventListener(name, handler, capture);
    }

    listening = false;
    tip = null;
}
