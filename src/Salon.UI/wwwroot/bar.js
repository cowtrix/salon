// What the bar needs that markup cannot do: its panel opens on focus or on the stand-in being pressed, closes on
// leaving or on being dismissed, Enter sends, and a key from anywhere leads to it.

const started = new WeakMap();
const narrow = window.matchMedia('(max-width: 640px)');

/** `bar`, where given, is told whether the window is narrow. */
export function start(wrap, bar) {
    if (!wrap || started.has(wrap)) {
        return;
    }

    const tell = () => bar?.invokeMethodAsync('Narrowed', narrow.matches).catch(() => { });
    narrow.addEventListener('change', tell);
    tell();

    const box = () => wrap.querySelector('textarea.bar-input');
    const fake = () => wrap.querySelector('[data-bar-open]');
    const set = (open) => wrap.toggleAttribute('data-open', open);

    // Once dismissed, the panel stays shut while focus moves about the bar: typing or a press opens it again.
    let dismissed = false;
    const reopen = () => {
        dismissed = false;
        set(true);
    };

    // The box is inside the panel, so the panel is shown before the box can take the focus.
    const open = () => {
        reopen();
        box()?.focus();
    };

    // The notice of a lost connection (lost.js) takes the focus and gives it back: neither is the person's doing.
    const notice = (at) => at instanceof Element && at.closest('#components-reconnect-modal') !== null;

    // Focus coming back to the stand-in from inside the panel is leaving it; from outside, it is arriving.
    wrap.addEventListener('focusin', (e) => {
        if (notice(e.relatedTarget)) {
            return;
        }

        if (e.target === fake()) {
            if (e.relatedTarget instanceof Node && wrap.contains(e.relatedTarget)) {
                set(false);
            } else if (!dismissed) {
                open();
            }
        } else if (!dismissed) {
            set(true);
        }
    });
    // Words handed to the server after a lost connection (lost.js) are not the person typing: they open nothing, and
    // the server stores them itself, unless they are on their way.
    wrap.addEventListener('input', (e) => {
        if (!e.handedOver) {
            reopen();
        }
    });
    // Kept here as well as by the server, which may not hear what is typed before a lost connection is noticed.
    wrap.addEventListener('input', (e) => {
        const at = e.target.dataset?.keep;
        if (!at || e.handedOver) {
            return;
        }

        try {
            if (e.target.value) {
                localStorage.setItem(at, e.target.value);
            } else {
                localStorage.removeItem(at);
            }
        } catch {
            // Storage that fails is ignored.
        }
    });
    // Buttons that lie on the stand-in: their press must not open the panel, which would cover them before the click.
    const aside = (e) => e.target instanceof Element && e.target.closest('.bar-others, .bar-question, .bar-side-details');
    wrap.addEventListener('pointerdown', (e) => {
        if (!aside(e)) {
            reopen();
        }
    });

    // The open panel covers the stand-in before the press ends, so no click would reach it: open on the press.
    wrap.addEventListener('mousedown', (e) => {
        if (aside(e)) {
            e.preventDefault();
            return;
        }

        if (e.button === 0 && e.target instanceof Element && e.target.closest('[data-bar-open]')) {
            e.preventDefault();
            open();
        }
    });

    // The focus goes to the stand-in first: hidden, the panel would drop a focus inside it to the page.
    const dismiss = () => {
        dismissed = true;
        fake()?.focus();
        set(false);
    };

    wrap.addEventListener('keydown', (e) => {
        // A dialog inside the bar takes its own Escape, which reaches it only if it is let by here.
        if (e.key === 'Escape' && !e.isComposing && !(e.target instanceof Element && e.target.closest('[aria-modal="true"], .modal-backdrop'))) {
            e.stopPropagation();
            dismiss();
        } else if (e.key === 'Enter' && !e.shiftKey && !e.isComposing && e.keyCode !== 229 && e.target === box()) {
            e.preventDefault();
            if (e.target.value.trim().length > 0) {
                e.target.form?.requestSubmit();
            }
        }
    });

    wrap.addEventListener('click', (e) => {
        if (!(e.target instanceof Element)) {
            return;
        }

        if (e.target.closest('[data-bar-close], [data-bar-details]')) {
            dismiss();
        } else if (e.target.closest('[data-bar-open]')) {
            open();
        }
    });

    // Focus lost to nothing, as when a control inside is disabled, leaves the panel open: only going elsewhere closes it.
    const outside = (e) => {
        if (e.target instanceof Node && !wrap.contains(e.target) && !notice(e.target)) {
            dismissed = false;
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
        open();
        // A question takes a stroke as words, so the key that leads to it writes none.
        if (stroke && input.value.length === 0 && !input.hasAttribute('data-question')) {
            input.value = '/';
            input.dispatchEvent(new Event('input', { bubbles: true }));
        }
    };

    document.addEventListener('pointerdown', outside, true);
    document.addEventListener('focusin', outside, true);
    document.addEventListener('keydown', key);
    started.set(wrap, { outside, key, open, tell });
}

export function open(wrap) {
    started.get(wrap)?.open();
}

/** Puts the focus on the first of these that is on the page, which closes a panel that is not pinned. */
export function back(selectors) {
    for (const selector of selectors) {
        const at = document.querySelector(selector);
        if (!at) {
            continue;
        }

        if (!at.matches('button, [tabindex]')) {
            at.tabIndex = -1;
        }

        at.focus();
        if (document.activeElement === at) {
            return;
        }
    }
}

export function stop(wrap) {
    const held = wrap && started.get(wrap);
    if (!held) {
        return;
    }

    document.removeEventListener('pointerdown', held.outside, true);
    document.removeEventListener('focusin', held.outside, true);
    document.removeEventListener('keydown', held.key);
    narrow.removeEventListener('change', held.tell);
    started.delete(wrap);
}
