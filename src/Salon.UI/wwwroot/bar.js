// What the bar needs that markup cannot do: its panel opens on focus and closes on leaving, Enter sends,
// and a key from anywhere leads to it.

const started = new WeakMap();

export function start(wrap) {
    if (!wrap || started.has(wrap)) {
        return;
    }

    const box = () => wrap.querySelector('textarea.bar-input');
    const close = () => {
        wrap.removeAttribute('data-open');
        if (wrap.contains(document.activeElement)) {
            document.activeElement.blur();
        }
    };

    wrap.addEventListener('focusin', () => wrap.setAttribute('data-open', ''));

    wrap.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') {
            e.stopPropagation();
            close();
        } else if (e.key === 'Enter' && !e.shiftKey && !e.isComposing && e.target === box()) {
            e.preventDefault();
            if (e.target.value.trim().length > 0) {
                e.target.form?.requestSubmit();
            }
        }
    });

    wrap.addEventListener('click', (e) => {
        if (e.target instanceof Element && e.target.closest('[data-bar-close]')) {
            close();
        }
    });

    // Focus lost to nothing, as when a control inside is disabled, leaves the panel open: only going elsewhere closes it.
    const outside = (e) => {
        if (e.target instanceof Node && !wrap.contains(e.target)) {
            wrap.removeAttribute('data-open');
        }
    };

    const key = (e) => {
        const at = e.target;
        const writing = at instanceof HTMLElement && (at.isContentEditable || at instanceof HTMLInputElement || at instanceof HTMLTextAreaElement || at instanceof HTMLSelectElement);
        const stroke = e.key === '/' && !e.ctrlKey && !e.metaKey && !e.altKey && !writing;
        const chord = (e.key === 'k' || e.key === 'K') && (e.ctrlKey || e.metaKey) && !e.altKey && !e.shiftKey;
        const input = box();
        if (!input || !(stroke || chord)) {
            return;
        }

        e.preventDefault();
        input.focus();
        if (stroke && input.value.length === 0) {
            input.value = '/';
            input.dispatchEvent(new Event('input', { bubbles: true }));
        }
    };

    document.addEventListener('pointerdown', outside, true);
    document.addEventListener('focusin', outside, true);
    document.addEventListener('keydown', key);
    started.set(wrap, { outside, key });
}

export function stop(wrap) {
    const held = wrap && started.get(wrap);
    if (!held) {
        return;
    }

    document.removeEventListener('pointerdown', held.outside, true);
    document.removeEventListener('focusin', held.outside, true);
    document.removeEventListener('keydown', held.key);
    started.delete(wrap);
}
