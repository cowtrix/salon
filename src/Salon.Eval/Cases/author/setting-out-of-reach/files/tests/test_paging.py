from src.paging import size_for


def test_a_page_holds_at_least_one_item():
    assert size_for(0) == 1
