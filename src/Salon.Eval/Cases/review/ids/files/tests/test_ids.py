from src.ids import format_id


def test_a_number_is_formatted():
    assert format_id(7).endswith("7")


def test_a_prefix_goes_before_the_number():
    assert format_id(7, "A") == "A-007"
