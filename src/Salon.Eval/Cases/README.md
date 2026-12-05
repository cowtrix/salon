# Cases

A case is a file `<name>.case.json` in this folder or below it. Its name is its path from
here without the ending, such as `owner/brief-a-ready-step`.

```json
{
  "kind": "…",       // one of the kinds the reader has been given
  "tokens": 40000,   // the most weighted tokens a right answer may use
  "uses": ["files"]  // optional: files and folders the case is made of, from this file's folder
}
```

A kind adds properties of its own. One it does not have is refused. The case's mark covers
this file and everything under `uses`.
