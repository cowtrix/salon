// The notice of a lost connection, which the server cannot draw. The framework finds it by its id, stops drawing its
// own, tries to reconnect and says here how that goes.
(() => {
    const notice = document.getElementById('components-reconnect-modal');
    if (!notice) {
        return;
    }

    let lost = false;

    // A modal dialog lies over everything else on the page and keeps the pointer and the focus from it.
    const show = () => {
        lost = true;
        if (!notice.open) {
            notice.setAttribute('aria-modal', 'true');
            notice.showModal();
        }
    };

    const hide = () => {
        lost = false;
        notice.removeAttribute('aria-modal');
        notice.close();
        // Words typed before the loss was noticed reach the server now. The wait lets what the server drew meanwhile
        // arrive first, and storage no longer matches a box whose words have since been sent.
        setTimeout(() => {
            for (const box of document.querySelectorAll('[data-keep]')) {
                if (!lost && box.value && box.value === localStorage.getItem(box.dataset.keep)) {
                    box.dispatchEvent(new Event('input', { bubbles: true }));
                }
            }
        }, 1000);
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
