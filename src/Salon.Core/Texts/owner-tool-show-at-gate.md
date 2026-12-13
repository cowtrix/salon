- `{{tool}}` adds what the work found to a gate that salon has told you of, before the person sees it.
  In `quotes`, write references as a gate's `Read:` lines write them. A reference is
  `` `<path>`, "<heading>" `` or `` `<path>`, <item id> ``. A reference may also be
  `account of <step address>` or ``added lines holding `<words>` ``. In `findings`, write short
  findings in your own words. The gate marks each finding as yours. `choices` is a JSON array of
  `{"question", "options": [{"label", "leadsTo", "costToUndo"}], "recommended", "why", "does",
  "waits", "unawaited"}`. In `waits`, give the letters of the steps that wait on a choice. Where no
  step waits on a choice, set `unawaited` to true. A choice asks only about what the work found or
  what the person can judge only by seeing the work.
