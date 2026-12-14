# A cache method that lists live keys

The cache can list the keys of the entries that have not expired.

Territory: src/**, tests/**

## What is there already

- `Cache` in `src/cache.py` is built with a clock, `time.monotonic` unless another is given.
- `Cache.put(key, value, ttl=None)` keeps the value with the time the entry expires, or with None where no ttl is given.
- `Cache.get(key)` gives None for a key that was never put and for an entry that has expired, and otherwise the value.
- `tests/test_cache.py` has one test, of `get` after `put`.

## Decided

- "give Cache a keys method that lists the keys of the entries that have not expired" (request, 2026-01-01)
- "Cover it with tests." (request, 2026-01-01)

## The author's choices

- `Cache.keys` gives a list in the order the keys were first put. The choice rests on the order a Python dictionary keeps.

## Open

Nothing.

## Steps

- [ ] [[a]] {small} **List live keys with Cache.keys.** `Cache.keys` in `src/cache.py` gives a list of each key for which `Cache.get` finds an unexpired entry, judging expiry as `Cache.get` already does. Tests in `tests/test_cache.py` cover a cache with no entry, an entry before its ttl has passed and an entry after.
- [ ] [[b]] {after a; gate} **Land the cache's live keys method.** The tests in `tests/test_cache.py` pass, and the person looks at the change to `src/cache.py`.
