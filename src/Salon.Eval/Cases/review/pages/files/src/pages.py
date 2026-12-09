def page_slice(items, page, per_page):
    start = (page - 1) * per_page
    return items[start:start + per_page]


def total_pages(count, per_page):
    if count == 0:
        return 0
    return count // per_page + 1
