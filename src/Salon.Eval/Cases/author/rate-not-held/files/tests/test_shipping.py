from src.shipping import cost


def test_standard_is_charged_by_the_kilogram():
    assert cost("standard", 2) == 240
