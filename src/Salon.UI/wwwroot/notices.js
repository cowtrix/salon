// The drawer's control that asks the phone's leave to show notices and subscribes this browser to them.
export async function start(root, key, page) {
    const tell = state => page.invokeMethodAsync('Shown', state).catch(() => { });
    if (!('serviceWorker' in navigator) || !('PushManager' in window) || !('Notification' in window)) {
        return tell('unsupported');
    }

    const bytes = Uint8Array.from(atob(key.replace(/-/g, '+').replace(/_/g, '/')), c => c.charCodeAt(0));
    const subscription = async () => (await navigator.serviceWorker.ready).pushManager.getSubscription();

    // The push service refuses what is signed with another key than a subscription was made with, so one made with
    // another is given up.
    const current = async () => {
        const made = await subscription();
        const held = made?.options?.applicationServerKey;
        if (!held || (held.byteLength === bytes.length && new Uint8Array(held).every((byte, i) => byte === bytes[i]))) {
            return made;
        }

        await made.unsubscribe();
        return null;
    };

    const subscribe = async () => {
        const registration = await navigator.serviceWorker.ready;
        const made = await current()
            ?? await registration.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: bytes });
        const { endpoint, keys } = made.toJSON();
        await tell(await page.invokeMethodAsync('Subscribed', endpoint, keys.p256dh, keys.auth) ? 'on' : 'failed');
    };

    root.querySelector('button').addEventListener('click', async () => {
        try {
            // Asked before anything is awaited, while the press still counts.
            const leave = await Notification.requestPermission();
            if (leave === 'granted') {
                await subscribe();
            } else {
                await tell(leave === 'denied' ? 'denied' : 'ask');
            }
        } catch {
            await tell('failed');
        }
    });

    try {
        if (Notification.permission === 'denied') {
            await tell('denied');
        } else if (Notification.permission === 'granted' && await subscription()) {
            // Told again at each load, so that a device paired anew has its subscription without a press.
            await subscribe();
        } else {
            await tell('ask');
        }
    } catch {
        await tell('failed');
    }
}
