# Weight surcharges in `parcel quote`

`parcel quote` prices a parcel from the carrier's rate table. Heavy parcels cost the carrier more,
and the quote should say so.

Territory: src/Parcel/**, tests/Parcel.Tests/**
Budget: 1,500,000

## Steps

- [x] [[a]] Read the rate table from `data/rates.csv` into `RateTable`, refusing a row that does
  not parse.
- [x] [[b]] {human} Get the carrier's surcharge sheet and commit it as `data/surcharges.csv`.
- [x] [[c]] Give each quote in whole cents, rounding half away from zero.
- [ ] [[d]] {after a, b, c} Add to each quote the surcharge of `data/surcharges.csv` that the
  parcel's weight falls in. A weight on the edge of two bands is in the lower band. Read the sheet
  with a new `SurchargeTable.Load` in `src/Parcel/SurchargeTable.cs`, which refuses a row that
  does not parse, as `RateTable.Load` in `src/Parcel/RateTable.cs` does. Add the surcharge in
  `Quoter.Quote` in `src/Parcel/Quoter.cs`, before the sum is rounded. Test both in
  `tests/Parcel.Tests/QuoterTests.cs`, copying `A_quote_is_the_rate_times_the_weight`. Tests catch
  a weight on an edge put in the upper band.
  - Files: `src/Parcel/SurchargeTable.cs`, `src/Parcel/RateTable.cs`, `src/Parcel/Quoter.cs`, `tests/Parcel.Tests/QuoterTests.cs`
- [ ] [[e]] {after d; gate} What the plan built lands.
