// The router hears a step through history before any listener of the page's that is added after its own. This one is
// added as the page is parsed, so detail.js hears of a step here first and can keep it from the router.
window.addEventListener('popstate', event => window.salonStep?.(event), true);

// The notice of a lost connection, which the server cannot draw. The framework finds it by its id, stops drawing its
// own, tries to reconnect and says here how that goes.
(() => {
    const notice = document.getElementById('components-reconnect-modal');
    if (!notice) {
        return;
    }

    let lost = false;
    // Counted, so that a return which another loss has overtaken closes nothing.
    let turn = 0;

    // A modal dialog lies over everything else on the page and keeps the pointer and the focus from it.
    const show = () => {
        lost = true;
        turn++;
        if (!notice.open) {
            notice.setAttribute('aria-modal', 'true');
            notice.showModal();
        }
    };

    // The server may not have heard what was typed before the loss was noticed, so the page is not current until it
    // has the words in the boxes. What it drew meanwhile arrives before it answers, which empties a box whose words it
    // did send; the words go before the notice does, so that a press after it follows them.
    const hide = async () => {
        const at = ++turn;
        try {
            await DotNet.invokeMethodAsync('Salon.UI', 'Salon.Heard');
        } catch {
            // A connection lost again says so itself.
        }

        if (at !== turn) {
            return;
        }

        for (const box of document.querySelectorAll('[data-keep]')) {
            // A radio is heard by change, and only the chosen one says what was chosen.
            const radio = box.type === 'radio';
            if (!radio || box.checked) {
                const words = new Event(radio ? 'change' : 'input', { bubbles: true });
                words.handedOver = true;
                box.dispatchEvent(words);
            }
        }

        lost = false;
        notice.removeAttribute('aria-modal');
        notice.close();
    };

    // The framework gives up after its last try; the server may still come back.
    const retry = async () => {
        if (!lost) {
            return;
        }

        try {
            if (await Blazor.reconnect()) {
                hide();
            } else {
                location.reload();
            }
        } catch {
            setTimeout(retry, 5000);
        }
    };

    notice.addEventListener('components-reconnect-state-changed', (e) => {
        const state = e.detail.state;
        if (state === 'hide') {
            hide();
        } else if (state === 'rejected' || state === 'resume-failed') {
            // The server answered and no longer has this page's session.
            location.reload();
        } else {
            show();
            if (state === 'failed') {
                retry();
            }
        }
    });

    // A browser may close a modal dialog on Escape whatever the page says.
    notice.addEventListener('close', () => {
        if (lost) {
            show();
        }
    });

    // Keys and presses the page listens for on its document would still act beneath the notice.
    for (const type of ['keydown', 'pointerdown']) {
        window.addEventListener(type, (e) => {
            if (lost) {
                e.stopImmediatePropagation();
                if (e.key === 'Escape') {
                    e.preventDefault();
                }
            }
        }, true);
    }
})();
