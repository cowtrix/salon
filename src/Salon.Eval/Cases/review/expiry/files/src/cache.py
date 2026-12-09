import time


class Cache:
    def __init__(self, clock=time.monotonic):
        self._clock = clock
        self._entries = {}

    def put(self, key, value):
        self._entries[key] = (value, self._clock())

    def get(self, key):
        entry = self._entries.get(key)
        return None if entry is None else entry[0]

    def size(self):
        return len(self._entries)
