Added `RateTable.Load` in `src/Parcel/RateTable.cs`, which reads `data/rates.csv` and refuses a row
that does not parse, naming its line. `Quoter` now takes the table. Numbers are read with the
invariant culture.
