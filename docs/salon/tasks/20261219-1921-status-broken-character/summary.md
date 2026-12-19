---
task: none
date: 2026-12-19
by: hand
---

# salon status printed a broken character

Asked to note it (2026-12-19). `salon status`, read through Git Bash, showed each ended task as
"Merged � into sal/pl-55". The byte salon wrote there is 0xFA, the middle dot in the console's
code page 437, which a reader expecting UTF-8 cannot show.

At the same sitting SAL-PL-55 landed at gate g (main at 382bf82b), on the person's word.

## Friction

- **salon's output depends on the code page of what started it.** Read in a console using code
  page 437 it is right; read through Git Bash, an agent's shell or a pipe it is broken. The person
  often reads it relayed, on a phone. Tracked by SAL-TK-627 (`20261219-1921-reviewed`).
