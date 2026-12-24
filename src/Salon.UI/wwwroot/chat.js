// What a conversation needs that markup cannot do: Enter sends, and a way back to the newest once scrolled away from it.

const started = new WeakSet();

// Wide enough for the panel to draw a conversation in rows, with the actions beside their messages.
const spreadQuery = '(min-width: 1100px)';

export function start(section, view) {
    if (!section || started.has(section)) {
        return;
    }
    started.add(section);

    if (view) {
        const wide = window.matchMedia(spreadQuery);
        const tell = () => view.invokeMethodAsync('SetSpread', wide.matches).catch(() => wide.removeEventListener('change', tell));
        wide.addEventListener('change', tell);
        tell();
    }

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

    // What is open and then the newest are first, at scroll position zero.
    const list = section.querySelector('.said-scroll');
    if (list) {
        list.addEventListener('scroll', () => section.classList.toggle('scrolled-away', list.scrollTop > 40), { passive: true });
    }

    section.addEventListener('click', (e) => {
        if (e.target instanceof Element && e.target.closest('[data-jump]') && list) {
            list.scrollTop = 0;
        }
    });
}
