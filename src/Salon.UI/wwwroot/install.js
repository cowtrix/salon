// Registers the worker for the whole page, which the worker's own folder would not give it: the server's answer for the
// worker allows it. A browser with no service workers, or one that refuses this one, keeps the page as it is.
navigator.serviceWorker?.register('_content/Salon.UI/worker.js', { scope: '/' }).catch(() => { });
