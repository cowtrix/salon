// What a conversation needs that markup cannot do: Enter sends, and a way back to the newest once scrolled away from it.

const started = new WeakSet();

export function start(section) {
    if (!section || started.has(section)) {
        return;
    }
    started.add(section);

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
