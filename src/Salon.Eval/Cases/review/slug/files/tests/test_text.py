from src.text import slug


def test_words_are_lowered_and_joined():
    assert slug("A  Good Day") == "a-good-day"
