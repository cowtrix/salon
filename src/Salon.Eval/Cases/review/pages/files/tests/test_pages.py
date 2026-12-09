from src.pages import page_slice, total_pages


def test_page_slice_returns_the_second_page():
    assert page_slice([1, 2, 3, 4, 5], 2, 2) == [3, 4]


def test_total_pages_counts_a_part_page():
    assert total_pages(7, 3) == 3


def test_no_items_need_no_page():
    assert total_pages(0, 3) == 0
