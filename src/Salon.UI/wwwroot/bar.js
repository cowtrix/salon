// What the bar needs that markup cannot do: its panel opens on focus and closes on leaving, Enter sends,
// and a key from anywhere leads to it.

const started = new WeakMap();

export function start(wrap) {
    if (!wrap || started.has(wrap)) {
        return;
    }

    const box = () => wrap.querySelector('textarea.bar-input');
    const set = (open) => {
        wrap.toggleAttribute('data-open', open);
        box()?.setAttribute('aria-expanded', open ? 'true' : 'false');
    };

    // Closing leaves the focus where it is: typing or a press in the bar opens the panel again.
    wrap.addEventListener('focusin', () => set(true));
    wrap.addEventListener('input', () => set(true));
    wrap.addEventListener('pointerdown', () => set(true));

    wrap.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') {
            e.stopPropagation();
            set(false);
        } else if (e.key === 'Enter' && !e.shiftKey && !e.isComposing && e.keyCode !== 229 && e.target === box()) {
            e.preventDefault();
            if (e.target.value.trim().length > 0) {
                e.target.form?.requestSubmit();
            }
        }
    });

    wrap.addEventListener('click', (e) => {
        if (e.target instanceof Element && e.target.closest('[data-bar-close]')) {
            box()?.focus();
            set(false);
        }
    });

    // Focus lost to nothing, as when a control inside is disabled, leaves the panel open: only going elsewhere closes it.
    const outside = (e) => {
        if (e.target instanceof Node && !wrap.contains(e.target)) {
            set(false);
        }
    };

    const key = (e) => {
        const at = e.target;
        const writing = at instanceof HTMLElement && (at.isContentEditable || at instanceof HTMLInputElement || at instanceof HTMLTextAreaElement || at instanceof HTMLSelectElement);
        const stroke = e.key === '/' && !e.ctrlKey && !e.metaKey && !e.altKey && !writing;
        const chord = (e.key === 'k' || e.key === 'K') && (e.ctrlKey || e.metaKey) && !e.altKey && !e.shiftKey;
        const input = box();
        if (!input || e.defaultPrevented || !(stroke || chord) || document.querySelector('[aria-modal="true"]')) {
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
