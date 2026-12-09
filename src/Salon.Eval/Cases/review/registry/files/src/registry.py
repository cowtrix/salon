class Registry:
    def __init__(self):
        self._values = {}

    def add(self, name, value):
        self._values[name] = value

    def get(self, name):
        return self._values.get(name)

    def remove(self, name):
        self._values.pop(name, None)
