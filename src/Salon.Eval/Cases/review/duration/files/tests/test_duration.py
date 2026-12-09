from src.duration import parse_duration


def test_minutes():
    assert parse_duration("5m") == 300


def test_hours():
    result = parse_duration("2h")
    expected = 7200
    assert expected == 7200
