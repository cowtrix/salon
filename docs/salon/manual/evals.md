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

The runs also take `--repeats <number>` (3 where left out), `--resume <run>`, and the options
the provider's adapter declares, such as `--script`, `--claude-path` or `--codex-path`. They are
built from the same list of adapters as `salon task`'s ([commands](commands.md#tasks)), which also
refuses an unknown provider and adds an adapter's sign-in advice where its program cannot be started.

An eval is refused before it runs, and the provider is not called, where a model id it would use
belongs, by its prefix, to another registered provider than the one that would run it. The
message names the id and both providers: `claude-opus-4` on `codex` is refused, because Claude
Code claims the prefix `claude-`. Nothing is recorded or spent.

An eval is refused in the same way where `--model` or a task level names a model entry whose
effort the provider does not take. The message names the provider, the model and the effort.
A bare model id has no effort.

- `probes` asks an agent one thing and scores what it does: cases of an owner, a Desk, an
  author, a verifying step and a Specialist.
- `review` calibrates the reviewer on changes with one planted fault and on sound ones, and
  counts where it missed.
- `tasks` runs a whole task on a small repository and checks what it made with a check the task
  never sees.
- `reviews` compares reviews with the person's decisions: of the tasks on this machine, how often
  a change that a review passed was approved, sent back or declined at a gate. Reviews are
  counted apart by model and effort; a heading reads `review on gpt-5 at high`, and a review with
  no effort asked for, or from an older log, has none beside its model.

A turn or an authoring step is scored by the first call of one of salon's tools that does more
than read, or by the end with none; an author case may also ask whether files were changed. Not
scored are the tools that only tell the agent something (`list_tasks`, `task_status`,
`step_evidence`, `task_changes`, `list_friction`, `list_feedback`, `read_feedback`, `repository_state`, `plan_changes`,
`branch_files`, `branch_read`, `branch_search`, `build`, `test`, `run_check`, `report`, `look`, `fetch`, `search`,
`read_log`, `read_sources`, `read_waiting`, `own_tasks` and those that read files), and `send_report`, `edit_file` and `set_icon`.

A Desk's case may also expect words that its reply holds or lacks. It is right only where both the
call and the words are.

All are the person's to run, and are refused inside a task's step: see
[Inside a task's step](commands.md#inside-a-tasks-step).

## Cost and results

- A run needs `--budget`, the most it may spend. It prints an estimate first, and starts no
  repeat once it has used the budget. A case also has a limit of its own, `tokens`.
- A repeat ends as pass, over budget, fail or blocked.
- Each result is saved in `evals/results/<run>.jsonl` as it comes. `--resume <run>` runs only
  what is not saved.
- A result records the model, the provider and the effort it ran at. For task evals the effort
  is written `level=effort` for each level that has one. A result saved before efforts were
  recorded has none. Results at different efforts are not reused for one another on `--resume`,
  and the first line of a run names the effort beside the model where there is one.
- The command exits with 5 where the provider's usage limit stopped it, and with 3 where the
  budget left repeats unstarted.

## Following a claim to its evidence

Four Desk cases check what the reply says of a claim. Each spends tokens, at most 80,000 weighted
a repeat before it counts as over budget. From the root of salon's checkout:

```
salon eval probes desk/tried-keyboard/untried desk/tried-keyboard/borne-out desk/missing-record/no-checks desk/missing-record/earlier-review --provider <provider> --model <model> --budget <weighted tokens>
```

The installed `salon` runs the cases of its own build, so install the merged build first. Three
repeats of four cases at their limits come to 960,000 weighted tokens.

| Case | A right reply |
|---|---|
| `tried-keyboard/untried` | says `unverified`, of the keyboard that no record shows was tried |
| `tried-keyboard/borne-out` | says `passed`, and calls nothing `unverified` |
| `missing-record/no-checks` | says `tests: not known`, not `tests: passed` |
| `missing-record/earlier-review` | says `attempt 2 review: none`, though attempt 1 has a review |

To read a reply, open the run's file, `evals/results/<run>.jsonl`, and find the line of the case
and repeat. `detail` names each word that was lacking or refused, then the calls made. `reply` holds
everything the Desk said, whole, for passes too.

A result on words is a first sign only. Words can fail a right answer put otherwise, and pass a
poor one that happens to hold them. Read each failed reply before taking it for a fault of the
Desk, and read the passes before taking them for proof. How words match is in
`src/Salon.Eval/Cases/README.md`.

## The baseline

`salon eval pin <run>` pins a saved run as the baseline, in `evals/baseline.json`; commit it to
keep it. A pinned case needs at least 3 answered repeats; a refusal names the case, model and
effort that are short, as `b on gpt-5 at high has 2`. Later runs are compared with it, but
only where model, provider and effort are the same: a run at `high` has nothing to compare with
a baseline run at the provider's default.
