# Evals

`salon eval` tries salon's agents against cases, so that a change to a prompt or a model can be
judged. A case is a file `<name>.case.json` under `src/Salon.Eval/Cases/`.
`src/Salon.Eval/Cases/README.md` says what each kind of case holds.

## Commands

```
salon eval probes [<case>...] --provider <provider> --model <model> --budget <weighted tokens>
salon eval review [<case>...] --provider <provider> --model <model> --budget <weighted tokens>
salon eval tasks [<case>...] --provider <provider> --budget <weighted tokens> [--model <level>=<model>]...
salon eval pin <run>
salon eval reviews
```

The runs also take `--repeats <number>` (3 where left out), `--resume <run>`, `--script`, and
`--claude-path` or `--codex-path`.

- `probes` asks an agent one thing and scores what it does: cases of an owner, a Desk, an
  author, a verifying step and a Specialist.
- `review` calibrates the reviewer on changes with one planted fault and on sound ones, and
  counts where it missed.
- `tasks` runs a whole task on a small repository and checks what it made with a check the task
  never sees.
- `reviews` compares reviews with the person's decisions: of the tasks on this machine, how often
  a change that a review passed was approved, sent back or declined at a gate.

A turn or an authoring step is scored by the first call of one of salon's tools that does more
than read, or by the end with none; an author case may also ask whether files were changed. Not
scored are the tools that only tell the agent something (`list_tasks`, `task_status`,
`step_evidence`, `task_changes`, `list_friction`, `repository_state`, `plan_changes`,
`build`, `test`, `report`, `look`, `fetch`,
`read_log`, `own_tasks` and those that read files), and `send_report` and `edit_file`.

All are the person's to run. Each refuses to run inside a task's step, which `SALON_STEP` marks.

## Cost and results

- A run needs `--budget`, the most it may spend. It prints an estimate first, and starts no
  repeat once it has used the budget. A case also has a limit of its own, `tokens`.
- A repeat ends as pass, over budget, fail or blocked.
- Each result is saved in `evals/results/<run>.jsonl` as it comes. `--resume <run>` runs only
  what is not saved.
- The command exits with 5 where the provider's usage limit stopped it, and with 3 where the
  budget left repeats unstarted.

## The baseline

`salon eval pin <run>` pins a saved run as the baseline, in `evals/baseline.json`; commit it to
keep it. A pinned case needs at least 3 answered repeats. Later runs are compared with it.
