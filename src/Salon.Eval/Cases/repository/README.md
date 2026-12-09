# Shop

A small library that prices a basket and its delivery.

- `src/Shop/` is the library.
- `tests/Shop.Tests/` is a console program that runs the tests: `dotnet run --project tests/Shop.Tests`.
  Its exit code is the number of tests that failed.
- `config/delivery.txt` holds the order total, in pence, from which delivery is free.

No package is used, and none may be added: the build runs with no network.
