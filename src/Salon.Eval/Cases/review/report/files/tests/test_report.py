from src.report import report


def test_each_line_ends_with_a_newline():
    assert report(["a", "b"]) == "a\nb\n"
