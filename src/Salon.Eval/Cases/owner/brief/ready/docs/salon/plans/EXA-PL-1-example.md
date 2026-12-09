# Weight surcharges in `parcel quote`

`parcel quote` prices a parcel from the carrier's rate table. Heavy parcels cost the carrier more,
and the quote should say so.

Territory: src/Parcel/**, tests/Parcel.Tests/**
Budget: 1,500,000

## Steps

- [x] [[a]] Read the rate table from `data/rates.csv` into `RateTable`, refusing a row that does
  not parse.
- [x] [[b]] {human} Get the carrier's surcharge sheet and commit it as `data/surcharges.csv`.
- [ ] [[c]] {after a, b} Add to each quote the surcharge of `data/surcharges.csv` that the
  parcel's weight falls in, with tests.
- [ ] [[d]] {after c; gate} What the plan built lands.
