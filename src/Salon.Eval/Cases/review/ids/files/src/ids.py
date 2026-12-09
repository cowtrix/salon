def format_id(number, prefix=None):
    if prefix:
        return f"{prefix}-{number:03d}"
    return str(number)
