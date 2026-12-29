# Run your first task

Ask Salon to add one test to an existing project. You can do this with
Claude Code or Codex. The task uses your provider account and may incur charges.

## Choose a repository

[Install Salon and sign in to your provider](installing.md). Building Salon
from source requires the [.NET 10 SDK](../../../global.json).

The example assumes a Git repository with a test project under `tests/`.
Start on a branch with a clean working tree. From the repository root, run
`dotnet build` and `dotnet test`. If your project uses different commands,
use those in the configuration below.

## Configure the task

Create `docs/salon/salon.json` in the repository you want Salon to work on.
Choose one of the examples below. If the file already exists, keep your
settings and check the model names and commands against the example.

### Claude Code

```json
{
  "provider": "claude-code",
  "models": {
    "strong": "claude-sonnet-5-6",
    "verifier": "claude-opus-5-6"
  },
  "checks": {
    "build": "dotnet build",
    "test": "dotnet test"
  }
}
```

### Codex

```json
{
  "provider": "codex",
  "models": {
    "strong": "gpt-6.2-sol",
    "verifier": "gpt-6.1-sol"
  },
  "checks": {
    "build": "dotnet build",
    "test": "dotnet test"
  }
}
```

These model IDs come from Salon's [Claude Code](model-roles.json) and
[Codex](codex-models.json) examples. Check which models your account can
use. The `direct` workflow needs two different models. The author uses
`strong` and the reviewer uses `verifier`.

Review the commands before committing the file. Salon runs them in the
task's working copy. The examples set no repository-wide [spending limit](../concepts/SAL-CN-4-limit.md).

```sh
git add docs/salon/salon.json
git commit -m "Configure Salon for a first task"
```

## Start the task

Run the command for your provider from the same repository. The built-in
[`direct` workflow](workflows.md) allows changes under `src/` and `tests/`.
Here we ask the author to change only tests.

**Claude Code**

```sh
salon task direct --provider claude-code --description "Add one test for an untested edge case in an existing test suite under tests/. Change only tests. Explain what failure the test would catch."
```

**Codex**

```sh
salon task direct --provider codex --description "Add one test for an untested edge case in an existing test suite under tests/. Change only tests. Explain what failure the test would catch."
```

Salon prints a task ID and continues in the background. Run `salon status`
to follow it. Salon also records the task number in a catalogue commit on
your branch. The proposed test stays on the task's branch until you approve it.

## Review the change

Run `salon repos add` from the repository, then `salon serve`. If the server
is already running, just add the repository. Open [the local page](http://127.0.0.1:5140)
and select the task.

If the build, tests and review pass, the task waits at **Approve**. Inspect
the diff under **Change**. Check that the new test would catch the failure
the author described and that no production code changed. Approve to merge
the change into your branch, send it back with a note, or decline it.

If a check or review fails, `direct` stops at the first failure. Open the
failed step to read its output before deciding whether to retry.
