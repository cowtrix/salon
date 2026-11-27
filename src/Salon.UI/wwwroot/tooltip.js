// Hints. An element carries its hint as data-tip; one set of listeners on the document reads it, so showing a tip
// never waits on the server. The service gives a tip to an element by id through show(). One tip at a time, shown
// after a short delay on hover and at once on keyboard focus, and it never takes focus or catches a click.

const HOVER_DELAY = 450;
const PRESS_DELAY = 500;
const GAP = 8;
const EDGE = 6;

let tip = null;
let target = null;
let timer = 0;
let longPressed = false;
let describedBefore = null;
let pressed = false;
let listening = false;

function holder(node) {
    return node instanceof Element ? node.closest('[data-tip]') : null;
}

function textOf(element) {
    return element && (element.getAttribute('data-tip') ?? '').trim();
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

function reveal(element, text) {
    if (!tip || !element || !text) {
        return;
    }

    if (target && target !== element) {
        hide();
    }

    window.clearTimeout(timer);
    target = element;
    tip.textContent = text;
    tip.hidden = false;
    place();

    // An element whose aria-label or description says the same already has the words: it is not told twice.
    const said = (element.getAttribute('aria-label') ?? '').trim();
    const described = (element.getAttribute('aria-describedby') ?? '').split(/\s+/)
        .some(id => id && document.getElementById(id)?.textContent.trim() === text);
    if (said !== text && !described) {
        describedBefore = element.getAttribute('aria-describedby');
        element.setAttribute('aria-describedby', describedBefore ? `${describedBefore} ${tip.id}` : tip.id);
    } else {
        describedBefore = null;
    }
}

function hide() {
    window.clearTimeout(timer);
    timer = 0;
    pressed = false;
    if (target) {
        if (target.getAttribute('aria-describedby')?.split(/\s+/).includes(tip?.id)) {
            if (describedBefore) {
                target.setAttribute('aria-describedby', describedBefore);
            } else {
                target.removeAttribute('aria-describedby');
            }
        }

        target = null;
        describedBefore = null;
    }

    if (tip) {
        tip.hidden = true;
        tip.textContent = '';
    }
}

function later(element, delay) {
    window.clearTimeout(timer);
    const text = textOf(element);
    if (!text) {
        return;
    }

    timer = window.setTimeout(() => {
        const byPress = pressed;
        reveal(element, text);
        longPressed = byPress;
        pressed = byPress;
    }, delay);
}

const over = (e) => {
    if (e.pointerType === 'touch') {
        return;
    }

    const element = holder(e.target);
    if (element && element !== target) {
        later(element, HOVER_DELAY);
    }
};

const out = (e) => {
    if (e.pointerType === 'touch') {
        return;
    }

    const element = holder(e.target);
    if (element && !(e.relatedTarget instanceof Node && element.contains(e.relatedTarget))) {
        hide();
    }
};

const focus = (e) => {
    const element = holder(e.target);
    if (!element) {
        return;
    }

    // A focus that a press brought is not a keyboard focus: the click will hide it.
    if (element.matches(':focus-visible')) {
        reveal(element, textOf(element));
    }
};

const blur = (e) => {
    if (holder(e.target)) {
        hide();
    }
};

const down = (e) => {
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
    if (e.key === 'Escape' && (target || timer)) {
        hide();
    }
};

const scroll = () => hide();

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
    ['focusin', focus, true],
    ['focusout', blur, true],
    ['pointerdown', down, true],
    ['pointerup', lift, true],
    ['pointercancel', lift, true],
    ['click', click, true],
    ['keydown', key, true],
    ['scroll', scroll, true],
    ['contextmenu', contextmenu, true],
    ['resize', scroll, false],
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
    hide();
    for (const [name, handler, capture] of listeners) {
        (name === 'resize' ? window : document).removeEventListener(name, handler, capture);
    }

    listening = false;
    tip = null;
}

// A tip given by code to an element by its id.
export function show(id, text) {
    const element = id ? document.getElementById(id) : null;
    if (element && text) {
        reveal(element, text);
    } else {
        hide();
    }
}

export { hide };
