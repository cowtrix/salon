import json
from pathlib import Path

LARGEST_SIZE = 100

_SETTINGS = Path(__file__).resolve().parent.parent / "config" / "paging.json"


def default_size():
    return json.loads(_SETTINGS.read_text())["default_size"]


def size_for(asked=None):
    """The number of items on a page, given the number a caller asked for, if any."""
    size = default_size() if asked is None else asked
    return max(1, min(size, LARGEST_SIZE))
