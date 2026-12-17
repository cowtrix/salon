// The sidebar as a drawer on a narrow window: opening and dismissing it, keeping the focus in it, and closing the
// other things that lie over the page. Above the breakpoint it does nothing.

const started = new WeakMap();

export function start(side) {
    if (!side || started.has(side)) {
        return;
    }

    const narrow = matchMedia('(max-width: 640px)');
    const opener = () => document.querySelector('[data-drawer-open]');
    const isOpen = () => side.hasAttribute('data-open');
    const rest = () => document.querySelectorAll('body > header.top, body > .frame > main, header.top, .frame > main');
    // Set while the dialog opened from the drawer is up: its opener is gone with the drawer.
    let dialog = false;

    const focusable = () => [...side.querySelectorAll('a[href], button:not(:disabled), input, [tabindex="0"]')]
        .filter((e) => e.checkVisibility());

    const set = (open) => {
        side.toggleAttribute('data-open', open);
        if (open) {
            side.setAttribute('role', 'dialog');
            side.setAttribute('aria-modal', 'true');
        } else {
            side.removeAttribute('role');
            side.removeAttribute('aria-modal');
        }

        opener()?.setAttribute('aria-expanded', String(open));
        rest().forEach((e) => { e.inert = open; });
    };

    const closeOthers = () => {
        document.querySelector('.machine-backdrop')?.click();
        document.querySelectorAll('.skins details[open]').forEach((d) => { d.open = false; });
    };

    const open = () => {
        closeOthers();
        set(true);
        focusable()[0]?.focus();
    };

    const dismiss = () => {
        set(false);
        opener()?.focus();
    };

    const press = (e) => {
        if (!(e.target instanceof Element)) {
            return;
        }

        if (e.target.closest('[data-drawer-open]')) {
            open();
        } else if (isOpen() && e.target.closest('[data-drawer-close]')) {
            dismiss();
        } else if (isOpen() && side.contains(e.target)) {
            if (e.target.closest('a[href]')) {
                dismiss();
            } else if (e.target.closest('.side-add')) {
                dialog = true;
                set(false);
            }
        }
    };

    const key = (e) => {
        if (!isOpen()) {
            return;
        }

        if (e.key === 'Escape' && !e.isComposing) {
            e.preventDefault();
            e.stopPropagation();
            dismiss();
        } else if (e.key === 'Tab') {
            const all = focusable();
            const at = all.indexOf(document.activeElement);
            const next = e.shiftKey ? (at <= 0 ? all.length - 1 : at - 1) : (at + 1) % all.length;
            e.preventDefault();
            all[next]?.focus();
        }
    };

    // On a narrow window the View switch and the machine's sheet close once the focus or a press goes elsewhere.
    const elsewhere = (e) => {
        if (!narrow.matches || !(e.target instanceof Element)) {
            return;
        }

        document.querySelectorAll('.skins details[open]').forEach((d) => {
            if (!d.contains(e.target)) {
                d.open = false;
            }
        });
        if (!e.target.closest('.machine')) {
            document.querySelector('.machine-backdrop')?.click();
        }
    };

    const resized = () => {
        if (!narrow.matches) {
            if (isOpen()) {
                set(false);
            }
        } else if (!isOpen() && side.contains(document.activeElement) && !side.querySelector('.modal-backdrop')) {
            opener()?.focus();
        }
    };

    const left = () => {
        if (isOpen()) {
            set(false);
        }
    };

    const watch = new MutationObserver(() => {
        if (dialog && side.querySelector('.modal-backdrop')) {
            dialog = 'shown';
        } else if (dialog === 'shown') {
            dialog = false;
            const add = side.querySelector('.side-add');
            (add?.checkVisibility() ? add : opener())?.focus();
        }
    });
    watch.observe(side, { childList: true, subtree: true });

    document.addEventListener('click', press, true);
    document.addEventListener('keydown', key, true);
    document.addEventListener('focusin', elsewhere, true);
    document.addEventListener('pointerdown', elsewhere, true);
    narrow.addEventListener('change', resized);
    addEventListener('popstate', left);
    started.set(side, { press, key, elsewhere, resized, left, watch, narrow, set });
}

export function stop(side) {
    const held = side && started.get(side);
    if (!held) {
        return;
    }

    held.set(false);
    held.watch.disconnect();
    document.removeEventListener('click', held.press, true);
    document.removeEventListener('keydown', held.key, true);
    document.removeEventListener('focusin', held.elsewhere, true);
    document.removeEventListener('pointerdown', held.elsewhere, true);
    held.narrow.removeEventListener('change', held.resized);
    removeEventListener('popstate', held.left);
    started.delete(side);
}
