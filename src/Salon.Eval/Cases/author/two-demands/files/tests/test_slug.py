from src.slug import slug_of


def test_a_word_is_put_in_lower_case():
    assert slug_of("Hello") == "hello"
