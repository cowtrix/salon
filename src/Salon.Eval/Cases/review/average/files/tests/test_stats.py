from src.stats import average


def test_average_of_two():
    assert average([2, 4]) == 3


def test_average_of_nothing_is_zero():
    assert average([]) == 0
