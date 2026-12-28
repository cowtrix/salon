// Salon's service worker: what a notice pushed to a phone arrives in. It has no handler of `fetch`, so it keeps no
// copy of any page and stands in front of no request.

// A newer worker takes the open pages at once: a press on a notice can only steer a page its worker has.
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', event => event.waitUntil(self.clients.claim()));

self.addEventListener('push', event => {
    const notice = event.data?.json() ?? {};
    event.waitUntil(self.registration.showNotification(notice.title ?? 'Salon', {
        body: notice.body,
        data: notice.url,
        icon: '/_content/Salon.UI/icons/salon-192.png',
    }));
});

self.addEventListener('notificationclick', event => {
    event.notification.close();
    const home = self.location.origin;
    const asked = new URL(event.notification.data ?? '/', home);
    const url = asked.origin === home ? asked.href : home + '/';
    event.waitUntil((async () => {
        const [open] = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
        if (open) {
            try {
                await (await open.focus()).navigate(url);
                return;
            } catch {
                // A window the worker cannot steer is left as it is.
            }
        }

        await self.clients.openWindow(url);
    })());
});
