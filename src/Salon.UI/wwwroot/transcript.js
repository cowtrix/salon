// What a step's transcript needs that markup cannot do: it opens at its newest entry, stays there while entries arrive,
// and is left where it is once the reader has scrolled up.

const started = new WeakSet();

export function follow(frame) {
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

    view.addEventListener('scroll', () => set(atBottom()), { passive: true });

    // A closed disclosure around the transcript gives it no height to scroll, so it is put at the bottom when it gets one.
    new ResizeObserver(() => {
        const was = height;
        height = view.clientHeight;
        if (was === 0 && height > 0 && following) {
            toBottom();
        }
    }).observe(view);

    new MutationObserver((changes) => {
        if (changes.some((c) => c.type !== 'attributes')) {
            if (following) {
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

    toBottom();
}
