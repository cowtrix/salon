// What a step's transcript needs that markup cannot do: it opens at its newest entry, stays there while entries arrive,
// and is left where it is once the reader has scrolled up.

const started = new WeakSet();

// Where the reader left each transcript they had scrolled up in, by its name: the frame goes with its tab.
const places = new Map();

export function follow(frame, name) {
    if (!frame || started.has(frame)) {
        return;
    }
    started.add(frame);

    const view = frame.querySelector('.transcript-scroll');
    let following = true;
    let height = 0;

    // A few pixels of give: a magnified page scrolls by fractions of one.
    const atBottom = () => view.scrollHeight - view.scrollTop - view.clientHeight < 4;
    const set = (value) => {
        following = value;
        frame.classList.toggle('scrolled-up', !value);
    };
    const toBottom = () => {
        set(true);
        view.scrollTop = view.scrollHeight;
    };

    let left = name ? places.get(name) : undefined;
    const restore = () => {
        set(false);
        view.scrollTop = left;
        left = undefined;
    };

    view.addEventListener('scroll', () => {
        set(atBottom());
        // A view that is being taken away has no height, and its position says nothing.
        if (name && view.clientHeight > 0) {
            if (following) {
                places.delete(name);
            } else {
                places.set(name, view.scrollTop);
            }
        }
    }, { passive: true });

    // A transcript that is not yet shown has no height to scroll, so it is put at the bottom when it gets one.
    new ResizeObserver(() => {
        const was = height;
        height = view.clientHeight;
        if (was === 0 && height > 0) {
            if (left !== undefined) {
                restore();
            } else if (following) {
                toBottom();
            }
        }
    }).observe(view);

    new MutationObserver((changes) => {
        if (changes.some((c) => c.type !== 'attributes')) {
            // What lies under a picture's dialog stays put until it is closed.
            if (following && !view.querySelector('dialog[open]')) {
                toBottom();
            }
        } else {
            // An entry the reader opened or closed stays under their eye, which may leave the newest out of view.
            set(atBottom());
        }
    }).observe(view, { childList: true, characterData: true, subtree: true, attributes: true, attributeFilter: ['open'] });

    frame.addEventListener('click', (e) => {
        if (e.target instanceof Element && e.target.closest('[data-bottom]')) {
            toBottom();
        }
    });

    if (left === undefined) {
        toBottom();
    } else if (view.clientHeight > 0) {
        restore();
    } else {
        set(false);
    }
}
