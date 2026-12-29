// Owns the view of the plane: where it is scrolled to, how far it is zoomed, and the grid behind it.
// The page draws inside the group this module moves and never writes that group's transform.

const planes = new WeakMap();

// How long a glide to a selected thing takes, and the zoom below which the stylesheet hides labels.
const GLIDE = 450;
const FAR = 0.3;

// How many times smaller than the window the whole picture may be made.
const OUT = 3;

function clamp(value, low, high) {
    return Math.min(high, Math.max(low, value));
}

/** The view last kept under the key, which stays in the session after the plane is left, or null. */
export function keptView(key) {
    try {
        const kept = JSON.parse(sessionStorage.getItem(key) ?? 'null');
        return kept && [kept.x, kept.y, kept.zoom].every(Number.isFinite)
            ? { scene: kept.scene, x: kept.x, y: kept.y, scale: kept.zoom }
            : null;
    } catch {
        return null;
    }
}

export function start(element, page, options) {
    const group = element.querySelector('.plane-view');
    const state = {
        element, group, page,
        bounds: options.bounds,
        maxZoom: options.maxZoom,
        grid: options.grid > 0 ? options.grid : 100,
        key: options.key,
        // The scene the view is of: the name of the scope drawn, empty at the top. Kept with the view.
        scene: options.scene ?? '',
        x: 0, y: 0, zoom: 1,
        // The box the view was last fitted to, until the user pans or zooms; a change of size fits it again.
        fitted: null,
        // The element's size when the view was last made to suit it.
        size: null,
        drag: null, dragged: false, settle: 0, frame: 0, wheel: null, byWheel: false,
        // The fingers on the plane, by pointer, and what two of them took hold of.
        fingers: new Map(), held: null, pinched: false,
        passage: Number((group.dataset.passage ?? '').split('|')[0]) || 0,
    };
    planes.set(element, state);

    const still = window.matchMedia('(prefers-reduced-motion: reduce)');
    const fittedKey = `${state.key}.fitted`;

    const apply = () => {
        group.style.transform = `translate(${-state.x * state.zoom}px, ${-state.y * state.zoom}px) scale(${state.zoom})`;
        // The grid's lines are never closer than 24 points on the screen: zoomed out, every fifth line is left.
        let cell = state.grid * state.zoom;
        while (cell > 0 && cell < 24) {
            cell *= 5;
        }
        element.style.backgroundSize = `${cell}px ${cell}px`;
        element.style.backgroundPosition = `${-state.x * state.zoom}px ${-state.y * state.zoom}px`;
        element.classList.toggle('far', state.zoom < FAR);
    };

    // Out until the whole picture is a small part of the view; in until one task fills it.
    const minZoom = () => {
        const { clientWidth: w, clientHeight: h } = element;
        return Math.min(w / (state.bounds.width * OUT), h / (state.bounds.height * OUT), state.maxZoom);
    };

    const report = () => {
        if (!sized()) {
            return;
        }
        const { clientWidth: w, clientHeight: h } = element;
        const view = { x: state.x, y: state.y, width: w / state.zoom, height: h / state.zoom, zoom: state.zoom };
        try {
            sessionStorage.setItem(state.key, JSON.stringify({ x: state.x, y: state.y, zoom: state.zoom, scene: state.scene }));
            if (state.fitted) {
                sessionStorage.setItem(fittedKey, JSON.stringify({ ...state.fitted, scene: state.scene }));
            } else {
                sessionStorage.removeItem(fittedKey);
            }
        } catch {
            // Storage may be refused; the view is then simply not kept.
        }
        // The page is told whether the user turned the wheel or pinched to get here, which a glide or a drag is not.
        const byWheel = state.byWheel;
        state.byWheel = false;
        // A view that settles while the connection is lost has no one to be told to.
        page.invokeMethodAsync('ViewSettled', view.x, view.y, view.width, view.height, view.zoom, byWheel, state.passage).catch(() => {});
    };

    const settle = () => {
        clearTimeout(state.settle);
        state.settle = setTimeout(report, 150);
    };

    // An element with no size yet has no view to work out: the view is left as it is until it has one.
    const sized = () => element.clientWidth > 0 && element.clientHeight > 0;

    const set = (x, y, zoom) => {
        if (!sized() || !Number.isFinite(x) || !Number.isFinite(y) || !Number.isFinite(zoom)) {
            return;
        }
        state.zoom = clamp(zoom, minZoom(), state.maxZoom);
        const { clientWidth: w, clientHeight: h } = element;
        const viewW = w / state.zoom, viewH = h / state.zoom;
        // Half a view of empty plane may show past each edge, and no more.
        state.x = clamp(x, state.bounds.x - viewW / 2, state.bounds.x + state.bounds.width - viewW / 2);
        state.y = clamp(y, state.bounds.y - viewH / 2, state.bounds.y + state.bounds.height - viewH / 2);
        apply();
    };

    const put = (x, y, zoom) => {
        state.x = x;
        state.y = y;
        state.zoom = zoom;
        apply();
    };

    const halt = () => {
        cancelAnimationFrame(state.frame);
        state.frame = 0;
        state.wheel = null;
    };

    // Moves the middle of the view and the zoom together, frame by frame, easing in and out. A free glide may
    // begin further in or out than the view is otherwise let go, and is held to the limits only where it ends.
    const glide = (cx, cy, zoom, free) => {
        halt();
        // A report still waiting from before the glide would tell the page of a view that is being left.
        clearTimeout(state.settle);
        state.byWheel = false;
        const { clientWidth: w, clientHeight: h } = element;
        const to = { cx, cy, zoom: clamp(zoom, minZoom(), state.maxZoom) };
        if (still.matches) {
            set(to.cx - w / to.zoom / 2, to.cy - h / to.zoom / 2, to.zoom);
            settle();
            return;
        }
        const from = { cx: state.x + w / state.zoom / 2, cy: state.y + h / state.zoom / 2, zoom: state.zoom };
        const began = performance.now();
        const step = (now) => {
            const t = clamp((now - began) / GLIDE, 0, 1);
            const e = t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2;
            const z = from.zoom * Math.pow(to.zoom / from.zoom, e);
            (free && t < 1 ? put : set)(from.cx + (to.cx - from.cx) * e - w / z / 2, from.cy + (to.cy - from.cy) * e - h / z / 2, z);
            if (t < 1) {
                state.frame = requestAnimationFrame(step);
            } else {
                state.frame = 0;
                settle();
            }
        };
        state.frame = requestAnimationFrame(step);
    };

    // The point half way between the first two fingers, and how far apart they are.
    const between = () => {
        const [a, b] = state.fingers.values();
        return { x: (a.x + b.x) / 2, y: (a.y + b.y) / 2, apart: Math.max(Math.hypot(a.x - b.x, a.y - b.y), 1) };
    };

    // What a pinch is worked out from: the zoom, how far apart the fingers are and the point of the plane between them.
    const hold = () => {
        // A glide stopped part way may be beyond the limits.
        set(state.x, state.y, state.zoom);
        const now = between(), rect = element.getBoundingClientRect();
        state.held = {
            zoom: state.zoom, apart: now.apart,
            x: state.x + (now.x - rect.left) / state.zoom, y: state.y + (now.y - rect.top) / state.zoom,
        };
    };

    // Worked out from the hold, not from the last move: each finger's move comes by itself, and between two of
    // them a limit would keep back a part of the zoom that the other does not undo.
    const pinch = () => {
        halt();
        clearTimeout(state.settle);
        state.fitted = null;
        state.pinched = true;
        const { held } = state, now = between(), rect = element.getBoundingClientRect();
        const zoom = clamp(held.zoom * now.apart / held.apart, minZoom(), state.maxZoom);
        set(held.x - (now.x - rect.left) / zoom, held.y - (now.y - rect.top) / zoom, zoom);
    };

    state.set = set;
    state.halt = halt;
    state.fit = (box, moving, free) => {
        if (!sized()) {
            state.wanted = box;
            return;
        }
        state.wanted = null;
        state.fitted = box;
        // A hold is of the picture as it was drawn: a pinch takes a new one after the view is moved.
        state.held = null;
        const { clientWidth: w, clientHeight: h } = element;
        // What is drawn may ask for room at the top of a narrow plane, where the switcher of views lies over it.
        const under = w < 500 ? Number(element.querySelector('[data-under]')?.getAttribute('data-under') ?? 0) : 0;
        const zoom = clamp(Math.min(w / box.width, (h - under) / box.height), minZoom(), state.maxZoom);
        const x = box.x + box.width / 2, y = box.y + box.height / 2 - under / zoom / 2;
        if (moving) {
            glide(x, y, zoom, free);
        } else {
            set(x - w / zoom / 2, y - h / zoom / 2, zoom);
        }
    };

    // Another scene has been drawn. Written with it: its number, the picture's bounds, the box to end on and,
    // where one scene opens into the other, the box that was in view and the box that is the same thing now.
    // The new scene is put with that box where the old one was on the screen, and the view glides from there.
    // This runs before the new scene is painted.
    const pass = () => {
        const [number, bounds, to, was, now, scene] = (group.dataset.passage ?? '').split('|');
        if (!to || Number(number) === state.passage) {
            return;
        }
        const box = (text) => {
            const [x, y, width, height] = text.split(',').map(Number);
            return { x, y, width, height };
        };
        state.passage = Number(number);
        state.scene = scene ?? '';
        state.bounds = box(bounds);
        halt();
        clearTimeout(state.settle);
        state.byWheel = false;
        if (was && now && sized() && !still.matches) {
            const a = box(was), b = box(now);
            const zoom = state.zoom * a.width / b.width;
            const sx = (a.x + a.width / 2 - state.x) * state.zoom, sy = (a.y + a.height / 2 - state.y) * state.zoom;
            put(b.x + b.width / 2 - sx / zoom, b.y + b.height / 2 - sy / zoom, zoom);
            state.fit(box(to), true, true);
        } else {
            state.fit(box(to));
            settle();
        }
    };
    state.passing = new MutationObserver(pass);
    state.passing.observe(group, { attributes: true, attributeFilter: ['data-passage'] });

    state.onWheel = (e) => {
        if (e.target.closest('.plane-key')) {
            return;
        }
        e.preventDefault();
        element.classList.add('pointed');
        state.byWheel = true;
        state.fitted = null;
        const rect = element.getBoundingClientRect();
        const px = e.clientX - rect.left, py = e.clientY - rect.top;
        // Zoom about the pointer: the point of the plane under it stays under it. A wheel that counts in lines
        // turns further per notch than one that counts in pixels.
        const turn = e.deltaMode === 1 ? e.deltaY * 30 : e.deltaY;
        const aim = state.wheel ? state.wheel.zoom : state.zoom;
        const zoom = clamp(aim * Math.exp(-turn * 0.0015), minZoom(), state.maxZoom);
        const about = (z) => {
            const wx = state.x + px / state.zoom, wy = state.y + py / state.zoom;
            set(wx - px / z, wy - py / z, z);
        };
        if (still.matches) {
            halt();
            about(zoom);
            settle();
            return;
        }

        // Each turn of the wheel sets where the zoom is going; the view closes a share of the distance each frame.
        const running = state.wheel !== null;
        if (!running) {
            halt();
        }
        state.wheel = { zoom, about };
        if (running) {
            return;
        }
        const step = () => {
            const wheel = state.wheel;
            if (!wheel) {
                return;
            }
            const left = Math.log(wheel.zoom / state.zoom);
            if (Math.abs(left) < 0.004) {
                wheel.about(wheel.zoom);
                state.wheel = null;
                state.frame = 0;
                settle();
                return;
            }
            // A zoom that will go no further, held at an edge or with nothing to measure, ends the turn too.
            const before = state.zoom;
            wheel.about(state.zoom * Math.exp(left * 0.3));
            if (state.zoom === before) {
                state.wheel = null;
                state.frame = 0;
                settle();
                return;
            }
            state.frame = requestAnimationFrame(step);
        };
        state.frame = requestAnimationFrame(step);
    };

    state.onDown = (e) => {
        if (e.button !== 0 || e.target.closest('.plane-key')) {
            return;
        }
        // A press that stops the view mid-move leaves it somewhere the page has not been told of.
        if (state.frame) {
            halt();
            state.fitted = null;
            // A passage stopped part way may be beyond the limits.
            set(state.x, state.y, state.zoom);
            report();
        } else if (state.byWheel) {
            // A turn of the wheel not yet reported is reported before the press, so that it is not taken
            // for a zoom away from whatever the press selects.
            clearTimeout(state.settle);
            report();
        }
        element.classList.add('pointed');
        if (e.pointerType === 'touch') {
            // The first finger down is the primary one: any other still held was never seen to lift.
            if (e.isPrimary) {
                state.fingers.clear();
            }
            state.fingers.set(e.pointerId, { x: e.clientX, y: e.clientY });
            if (state.fingers.size > 1) {
                // Two fingers are no drag of one, and no click of theirs is a choice.
                state.drag = null;
                state.dragged = true;
                element.classList.add('dragging');
                for (const id of state.fingers.keys()) {
                    element.setPointerCapture(id);
                }
                hold();
                return;
            }
        }
        state.drag = { id: e.pointerId, px: e.clientX, py: e.clientY, x: state.x, y: state.y };
        state.dragged = false;
        state.pinched = false;
    };

    state.onMove = (e) => {
        const finger = state.fingers.get(e.pointerId);
        if (finger) {
            const pinching = state.fingers.size > 1;
            if (pinching && !state.held) {
                hold();
            }
            finger.x = e.clientX;
            finger.y = e.clientY;
            if (pinching) {
                pinch();
                return;
            }
        }
        const drag = state.drag;
        if (!drag || drag.id !== e.pointerId) {
            return;
        }
        const dx = e.clientX - drag.px, dy = e.clientY - drag.py;
        if (!state.dragged && Math.hypot(dx, dy) < 4) {
            return;
        }
        if (!state.dragged) {
            state.dragged = true;
            element.setPointerCapture(e.pointerId);
            element.classList.add('dragging');
        }
        // On every move: a finger left of a pinch has dragged from the start, and its pan is the user's own too.
        state.fitted = null;
        set(drag.x - dx / state.zoom, drag.y - dy / state.zoom, state.zoom);
    };

    state.onUp = (e) => {
        if (state.fingers.delete(e.pointerId) && state.fingers.size > 0) {
            if (state.fingers.size > 1) {
                hold();
            } else {
                // The finger left goes on panning from where it is.
                const [[id, at]] = state.fingers;
                state.drag = { id, px: at.x, py: at.y, x: state.x, y: state.y };
            }
            return;
        }
        if (state.drag && state.drag.id === e.pointerId) {
            state.drag = null;
            if (state.dragged) {
                element.classList.remove('dragging');
                // A pinch is told as a turn of the wheel is, and only now, so that no scene changes under a finger.
                if (state.pinched) {
                    state.byWheel = true;
                    state.pinched = false;
                }
                settle();
            }
        }
    };

    // The click that ends a drag or a pinch is not a choice of whatever it ended on. The key's clicks are its own.
    state.onClick = (e) => {
        if (state.dragged && !e.target.closest('.plane-key')) {
            // While a finger is still down, another such click may come.
            state.dragged = state.fingers.size > 0;
            e.stopPropagation();
            e.preventDefault();
        }
    };

    // The keys the plane moves by must not also scroll the page. One of them, or Enter or Tab, says the keyboard
    // is in use, which a press or the wheel takes back: the stylesheet marks the focus only meanwhile.
    state.onKey = (e) => {
        if (['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', ' ', 'Enter', 'Tab'].includes(e.key)) {
            element.classList.remove('pointed');
        }
        if (e.target === element && ['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', ' '].includes(e.key)) {
            e.preventDefault();
        }
    };

    // A fitted view is fitted again. One the user made keeps its zoom and what is in its middle.
    state.onResize = () => {
        if (!sized()) {
            return;
        }
        const { clientWidth: w, clientHeight: h } = element;
        const was = state.size;
        state.size = { w, h };
        state.held = null;
        if (state.wanted) {
            state.fit(state.wanted);
        } else if (was && (was.w !== w || was.h !== h)) {
            if (state.fitted) {
                halt();
                state.fit(state.fitted);
            } else {
                const zoom = clamp(state.zoom, minZoom(), state.maxZoom);
                set(state.x + was.w / state.zoom / 2 - w / zoom / 2, state.y + was.h / state.zoom / 2 - h / zoom / 2, zoom);
            }
        }
        set(state.x, state.y, state.zoom);
        settle();
    };

    element.addEventListener('wheel', state.onWheel, { passive: false });
    element.addEventListener('pointerdown', state.onDown);
    element.addEventListener('pointermove', state.onMove);
    element.addEventListener('pointerup', state.onUp);
    element.addEventListener('pointercancel', state.onUp);
    element.addEventListener('click', state.onClick, true);
    element.addEventListener('keydown', state.onKey);
    state.resize = new ResizeObserver(state.onResize);
    state.resize.observe(element);

    let kept = null, fitted = null;
    try {
        kept = JSON.parse(sessionStorage.getItem(state.key) ?? 'null');
        fitted = JSON.parse(sessionStorage.getItem(fittedKey) ?? 'null');
    } catch {
        kept = null;
    }

    // A view or box kept for another scene, or by a build that named none, is of another picture.
    if (kept?.scene !== state.scene) {
        kept = null;
    }
    if (fitted?.scene !== state.scene) {
        fitted = null;
    }

    if (sized()) {
        state.size = { w: element.clientWidth, h: element.clientHeight };
    }

    if (options.show) {
        state.fit(options.show);
    } else if (fitted) {
        state.fit({ x: fitted.x, y: fitted.y, width: fitted.width, height: fitted.height });
    } else if (kept && Number.isFinite(kept.x) && Number.isFinite(kept.y) && Number.isFinite(kept.zoom)) {
        set(kept.x, kept.y, kept.zoom);
    } else {
        state.fit(options.first ?? state.bounds);
    }

    element.classList.add('ready');
    report();
}

// The picture grew or shrank: the furthest the view may go follows it. The view itself stays where it is.
export function resize(element, bounds) {
    const state = planes.get(element);
    if (state) {
        state.bounds = bounds;
    }
}

export function moveTo(element, box) {
    // A plane covered by the detail on a narrow window stays where it was left, for the way back.
    if (getComputedStyle(element).visibility === 'hidden') {
        return;
    }

    const state = planes.get(element);
    if (state) {
        state.fit(box, true);
    }
}

export function stop(element) {
    const state = planes.get(element);
    if (!state) {
        return;
    }
    clearTimeout(state.settle);
    state.halt();
    state.resize.disconnect();
    state.passing.disconnect();
    element.removeEventListener('wheel', state.onWheel);
    element.removeEventListener('pointerdown', state.onDown);
    element.removeEventListener('pointermove', state.onMove);
    element.removeEventListener('pointerup', state.onUp);
    element.removeEventListener('pointercancel', state.onUp);
    element.removeEventListener('click', state.onClick, true);
    element.removeEventListener('keydown', state.onKey);
    planes.delete(element);
}
