# report() can write its text to a file

The report can be written to a file as well as returned.

Territory: src/**, tests/**

## What is there already

- `report(lines)` in `src/report.py` returns the lines as one text, each line ended by a newline.
- `tests/test_report.py` has one test, of the text `report` returns.

## Decided

- "let report in src/report.py also write its text to a file where a path is given, replacing a file already there, and still return the text" (request, 2026-01-01)
- "Cover it with tests." (request, 2026-01-01)
- A relative path is taken from the folder that a new environment variable, `REPORT_DIR`, names, where the variable is set.

## The author's choices

- The file is written as UTF-8. The choice rests on UTF-8 holding any text that `report` can return.

## Open

Nothing.

## Steps

- [ ] [[a]] {small} **Write report() output to a file.** `report` in `src/report.py` takes an optional `path`, writes the returned text there as UTF-8, replacing a file already there, and takes a relative path from `REPORT_DIR` where the variable is set. Tests in `tests/test_report.py` cover no path, a new file, a file already there, and a relative path with `REPORT_DIR` set.
- [ ] [[b]] {after a; gate} **Land report() writing to a file.** The tests in `tests/test_report.py` pass, and the person looks at the change to `src/report.py`.
