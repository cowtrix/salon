import time


class Cache:
    def __init__(self, clock=time.monotonic):
        self._clock = clock
        self._entries = {}

    def put(self, key, value, ttl=None):
        expires = None if ttl is None else self._clock() + ttl
        self._entries[key] = (value, expires)

    def get(self, key):
        entry = self._entries.get(key)
        return None if entry is None else entry[0]
