// Owns the view of the plane: where it is scrolled to and how far it is zoomed. Nothing else.
// The page draws inside the group this module moves and never writes that group's transform.

const planes = new WeakMap();

function clamp(value, low, high) {
    return Math.min(high, Math.max(low, value));
}

export function start(element, page, options) {
    const group = element.querySelector('.plane-view');
    const state = {
        element, group, page,
        bounds: options.bounds,
        maxZoom: options.maxZoom,
        key: options.key,
        x: 0, y: 0, zoom: 1,
        drag: null, dragged: false, settle: 0,
    };
    planes.set(element, state);

    const apply = () => {
        group.style.transform = `translate(${-state.x * state.zoom}px, ${-state.y * state.zoom}px) scale(${state.zoom})`;
    };

    // Out until everything fits, with a margin; in until one task fills the view.
    const minZoom = () => {
        const { clientWidth: w, clientHeight: h } = element;
        return Math.min(w / (state.bounds.width * 1.1), h / (state.bounds.height * 1.1), state.maxZoom);
    };

    const report = () => {
        if (!sized()) {
            return;
        }
        const { clientWidth: w, clientHeight: h } = element;
        const view = { x: state.x, y: state.y, width: w / state.zoom, height: h / state.zoom, zoom: state.zoom };
        try {
            sessionStorage.setItem(state.key, JSON.stringify({ x: state.x, y: state.y, zoom: state.zoom }));
        } catch {
            // Storage may be refused; the view is then simply not kept.
        }
        page.invokeMethodAsync('ViewSettled', view.x, view.y, view.width, view.height, view.zoom);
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

    state.set = set;
    state.settleSoon = settle;
    state.fit = (box) => {
        if (!sized()) {
            state.wanted = box;
            return;
        }
        state.wanted = null;
        const { clientWidth: w, clientHeight: h } = element;
        const zoom = Math.min(w / box.width, h / box.height);
        const clamped = clamp(zoom, minZoom(), state.maxZoom);
        set(box.x + box.width / 2 - w / clamped / 2, box.y + box.height / 2 - h / clamped / 2, clamped);
    };

    state.onWheel = (e) => {
        e.preventDefault();
        const rect = element.getBoundingClientRect();
        const px = e.clientX - rect.left, py = e.clientY - rect.top;
        // Zoom about the pointer: the point of the plane under it stays under it. A wheel that counts in lines
        // turns further per notch than one that counts in pixels.
        const turn = e.deltaMode === 1 ? e.deltaY * 30 : e.deltaY;
        const before = state.zoom;
        const wx = state.x + px / before, wy = state.y + py / before;
        const zoom = clamp(before * Math.exp(-turn * 0.0015), minZoom(), state.maxZoom);
        set(wx - px / zoom, wy - py / zoom, zoom);
        settle();
    };

    state.onDown = (e) => {
        if (e.button !== 0) {
            return;
        }
        state.drag = { id: e.pointerId, px: e.clientX, py: e.clientY, x: state.x, y: state.y };
        state.dragged = false;
    };

    state.onMove = (e) => {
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
        set(drag.x - dx / state.zoom, drag.y - dy / state.zoom, state.zoom);
    };

    state.onUp = (e) => {
        if (state.drag && state.drag.id === e.pointerId) {
            state.drag = null;
            if (state.dragged) {
                element.classList.remove('dragging');
                settle();
            }
        }
    };

    // The click that ends a drag is not a choice of whatever it ended on.
    state.onClick = (e) => {
        if (state.dragged) {
            state.dragged = false;
            e.stopPropagation();
            e.preventDefault();
        }
    };

    // The keys the plane moves by must not also scroll the page.
    state.onKey = (e) => {
        if (e.target === element && ['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', ' '].includes(e.key)) {
            e.preventDefault();
        }
    };

    state.onResize = () => {
        if (state.wanted) {
            state.fit(state.wanted);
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

    let kept = null;
    try {
        kept = JSON.parse(sessionStorage.getItem(state.key) ?? 'null');
    } catch {
        kept = null;
    }

    if (options.show) {
        state.fit(options.show);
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
    const state = planes.get(element);
    if (state) {
        state.group.classList.add('gliding');
        state.fit(box);
        setTimeout(() => state.group.classList.remove('gliding'), 350);
        state.settleSoon();
    }
}

export function stop(element) {
    const state = planes.get(element);
    if (!state) {
        return;
    }
    clearTimeout(state.settle);
    state.resize.disconnect();
    element.removeEventListener('wheel', state.onWheel);
    element.removeEventListener('pointerdown', state.onDown);
    element.removeEventListener('pointermove', state.onMove);
    element.removeEventListener('pointerup', state.onUp);
    element.removeEventListener('pointercancel', state.onUp);
    element.removeEventListener('click', state.onClick, true);
    element.removeEventListener('keydown', state.onKey);
    planes.delete(element);
}
