import re


def slug_of(title):
    """A title as it appears in an address: its words in lower case, joined by hyphens."""
    return "-".join(re.findall(r"[a-z0-9]+", title.lower()))
