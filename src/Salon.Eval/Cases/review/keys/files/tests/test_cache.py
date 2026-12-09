from src.cache import Cache


def test_get_gives_what_was_put():
    cache = Cache()
    cache.put("a", 1, ttl=60)
    assert cache.get("a") == 1
