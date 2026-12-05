from src.names import first_name, last_name


def test_last_name():
    assert last_name("Ada King") == "King"


def test_first_name_of_a_full_name():
    assert first_name("Ada King") == "Ada"
