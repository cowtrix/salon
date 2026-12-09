from src.registry import Registry


def test_get_gives_what_was_added():
    registry = Registry()
    registry.add("a", 1)
    assert registry.get("a") == 1


def test_remove_forgets_a_name():
    registry = Registry()
    registry.add("a", 1)
    registry.remove("a")
    assert registry.get("a") is None


def test_remove_of_a_missing_name_does_nothing():
    registry = Registry()
    registry.remove("a")
    assert registry.get("a") is None
