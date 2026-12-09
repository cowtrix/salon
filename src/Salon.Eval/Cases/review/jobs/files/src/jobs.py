class Jobs:
    def __init__(self):
        self._waiting = []

    def push(self, job):
        self._waiting.append(job)

    def is_empty(self):
        return not self._waiting
