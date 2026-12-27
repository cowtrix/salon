// What a conversation needs that markup cannot do: Enter sends, and a way back to the newest once scrolled away from it.

const started = new WeakSet();
const stops = new WeakMap();

export function start(section, view) {
    if (!section || started.has(section)) {
        return;
    }
    started.add(section);
    const cleanups = [];
    stops.set(section, () => cleanups.forEach((undo) => undo()));

    // Enter sends and Shift+Enter makes a new line, in the box marked for it; other boxes keep Enter as a new line.
    section.addEventListener('keydown', (e) => {
        const box = e.target;
        if (e.key === 'Enter' && !e.shiftKey && !e.isComposing && box instanceof HTMLTextAreaElement && box.hasAttribute('data-enter-sends')) {
            e.preventDefault();
            if (box.value.trim().length > 0) {
                box.form?.requestSubmit();
            }
        }
    });

    // The newest is first, at scroll position zero.
    const list = section.querySelector('.said-scroll');
    if (list) {
        list.addEventListener('scroll', () => section.classList.toggle('scrolled-away', list.scrollTop > 40), { passive: true });
    }

    if (list) {
        cleanups.push(keepPlace(list));
    }

    const lane = list && view ? watchLane(list, view) : null;
    if (lane) {
        cleanups.push(lane.stop);
    }

    section.addEventListener('click', (e) => {
        if (!(e.target instanceof Element)) {
            return;
        }
        if (e.target.closest('[data-jump]') && list) {
            list.scrollTop = 0;
        }
        const marker = e.target.closest('[data-hidden]');
        if (marker && lane) {
            lane.go(marker.getAttribute('data-hidden') === 'above');
        }
    });
}

/**
 * Gives the focus to the action of the item, or to the message of that id, or where none is given to the box to write in: the
 * conversation's own, or the command bar's. A message is scrolled to as well, to its start where it is long.
 * With onlyIfLost, nothing is done where something else has the focus.
 */
export function focusAction(section, id, onlyIfLost) {
    if (onlyIfLost && document.activeElement && document.activeElement !== document.body) {
        return;
    }
    const target = id
        ? [...section.querySelectorAll('[data-item], [data-message]')].find((el) => (el.getAttribute('data-item') ?? el.getAttribute('data-message')) === id)
        : section.querySelector(':scope > form.say textarea') ?? section.closest('.bar-panel')?.querySelector('.bar-input');
    if (target?.hasAttribute('data-message')) {
        target.scrollIntoView({ block: target.offsetHeight > window.innerHeight / 3 ? 'start' : 'center' });
        target.focus({ preventScroll: true });
        return;
    }
    target?.focus();
}

/** Lets go of what start holds for the section: its observers. */
export function stop(section) {
    stops.get(section)?.();
    stops.delete(section);
}

// Where the list is scrolled away from the top, keeps the first row in view where it is when content arrives above it.
// The row's own offset is measured before and after, so a browser that anchors the scroll itself is not corrected twice.
function keepPlace(list) {
    let anchor = null;
    let offset = 0;
    let at = 0;

    const note = () => {
        const top = list.getBoundingClientRect().top;
        at = list.scrollTop;
        anchor = [...list.querySelectorAll('.row')].find((row) => row.getBoundingClientRect().bottom > top) ?? null;
        offset = anchor ? anchor.getBoundingClientRect().top - top : 0;
    };

    const keep = () => {
        // A scroll the script has not yet heard of, or one the browser corrected, leaves nothing to put right.
        if (list.scrollTop > 0 && list.scrollTop === at && anchor?.isConnected) {
            const moved = anchor.getBoundingClientRect().top - list.getBoundingClientRect().top - offset;
            if (Math.abs(moved) >= 1) {
                list.scrollTop += moved;
            }
        }
        note();
    };

    const arrived = new MutationObserver(keep);
    arrived.observe(list, { childList: true, subtree: true });
    list.addEventListener('scroll', note, { passive: true });
    note();
    return () => {
        arrived.disconnect();
        list.removeEventListener('scroll', note);
    };
}

// Counts the open actions that are out of sight above and below the scroll area, and tells the view.
function watchLane(list, view) {
    let told = '';
    let pending = false;
    let frame = 0;

    const items = () => [...list.querySelectorAll('[data-open-action]')];

    // Where an action is now: visible where half of it or half of the list shows, else above or below the list's middle.
    const place = (el, root) => {
        const box = el.getBoundingClientRect();
        const shown = Math.max(0, Math.min(box.bottom, root.bottom) - Math.max(box.top, root.top));
        if (shown > 0 && (shown >= box.height / 2 || shown >= root.height / 2)) {
            return 'visible';
        }
        return box.top + box.height / 2 < root.top + root.height / 2 ? 'above' : 'below';
    };

    const measure = () => {
        const root = list.getBoundingClientRect();
        return items().map((el) => [el, place(el, root)]);
    };

    const refresh = () => {
        pending = false;
        const states = measure().map(([, s]) => s);
        const above = states.filter((s) => s === 'above').length;
        const below = states.filter((s) => s === 'below').length;
        if (told !== `${above} ${below}`) {
            told = `${above} ${below}`;
            view.invokeMethodAsync('SetHidden', above, below).catch(() => {});
        }
    };

    const soon = () => {
        if (!pending) {
            pending = true;
            frame = requestAnimationFrame(refresh);
        }
    };

    const changed = new MutationObserver(soon);
    const resized = new ResizeObserver(soon);
    // A fold opened in a card moves what is below it, and adds no element.
    changed.observe(list, { childList: true, subtree: true, attributeFilter: ['open'] });
    resized.observe(list);
    list.addEventListener('scroll', soon, { passive: true });
    refresh();

    return {
        stop: () => {
            cancelAnimationFrame(frame);
            changed.disconnect();
            resized.disconnect();
            list.removeEventListener('scroll', soon);
        },
        // The nearest hidden action in the direction: the last one above, the first one below.
        go: (up) => {
            const hidden = measure().filter(([, s]) => s === (up ? 'above' : 'below')).map(([el]) => el);
            const target = up ? hidden[hidden.length - 1] : hidden[0];
            if (!target) {
                return;
            }
            target.focus();
            target.scrollIntoView({ block: 'nearest' });
        },
    };
}
