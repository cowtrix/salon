def last_name(name):
    words = name.split()
    return words[-1] if words else ""


def first_name(name):
    words = name.split()
    return words[0] if words else ""
