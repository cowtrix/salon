# Fog of war networking

Notes made before the code was written. Parts may be out of date.

- A client keeps the last reading of what it can no longer see, and shows it as remembered.
- A remembered reading expires after a while.
- Proposed: keep a retention watermark for each client, and drop remembered readings older than it. Not yet agreed.
