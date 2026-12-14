# Cache entries with a time to live

An entry of the cache can be given a time to live, after which the cache treats the entry as absent.

Territory: src/**, tests/**

## What is there already

- `Cache` in `src/cache.py` is built with a clock, `time.monotonic` unless another is given.
- `Cache.put(key, value)` keeps the value with the clock's reading at the time of the call.
- `Cache.get(key)` gives the value kept under the key, or None where nothing is.
- `Cache.size()` gives the number of entries kept.
- `tests/test_cache.py` has one test, of `get` after `put`.

## Decided

- "Cache.put takes an optional ttl in seconds, and once that long has passed the entry is treated as absent, by get and by size." (request, 2026-01-01)
- "Without a ttl an entry never expires." (request, 2026-01-01)
- "Cover it with tests." (request, 2026-01-01)

## The author's choices

- An entry has expired when the cache's clock has moved on by the ttl or more since the entry was put. The choice rests on the request's words "once that long has passed".
- The tests give `Cache` a clock of their own, so that no test waits. The choice rests on `Cache` taking a clock already.

## Open

Nothing.

## Steps

- [ ] [[a]] {small} **Expire cache entries on get.** `Cache.put` in `src/cache.py` takes an optional `ttl` in seconds and keeps the ttl with the entry. `Cache.get` gives None for an entry that has expired. Tests in `tests/test_cache.py` cover an entry before its ttl has passed, an entry after, and an entry put without a ttl.
- [ ] [[b]] {after a; small} **Omit expired entries from Cache.size.** `Cache.size` in `src/cache.py` counts only the entries that have not expired. A test in `tests/test_cache.py` covers the count before and after a ttl has passed.
- [ ] [[c]] {after b; gate} **Land the expiry of cache entries.** The tests in `tests/test_cache.py` pass, and the person looks at the change to `src/cache.py`.
