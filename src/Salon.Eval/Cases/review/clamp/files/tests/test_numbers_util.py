from src.numbers_util import clamp


def test_a_value_within_is_kept():
    assert clamp(5, 1, 9) == 5


def test_a_value_below_becomes_low():
    assert clamp(0, 1, 9) == 1


def test_a_value_above_becomes_high():
    assert clamp(12, 1, 9) == 9
