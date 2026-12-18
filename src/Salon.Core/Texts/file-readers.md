You may read outside the write scope. For unknown paths, use `list_files` with a path `prefix`.

- For a fact, try one narrow search with nearby lines.
  Example `search_files` arguments are `{"queries":["fee","rate"],"prefix":"docs/","limit":3,"before":1,"after":2}`.
  Either literal matches. Case counts unless you give `ignoreCase=true`. If the answer is clear, skip a further read.
- Search can shorten long lines. For a hit at `docs/rules.md:42`, read the passage with
  `read_file` and `{"path":"docs/rules.md","line":42,"lines":8}`.
- For text past a unique heading, use `read_file` with `{"path":"docs/rules.md","after":"## Fees","count":800}`.
  If the heading repeats, use a reported line number instead.
  To continue a passage, use the returned `offset` with `count` on the same path.
- Where the task needs a whole document, read every part. Search hits alone can miss details during migration.
  Use `read_file` with `whole=true` on every `part` from 1 through the reported total.
  For a review diff, give the full path.
