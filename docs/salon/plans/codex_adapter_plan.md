# A Codex adapter

## Decision after the experiment, 16 December 2026

Keep the rule that an agent has no shell. Try a reviewer first. It needs a way to
find and read files, including the change in scratch. Hold author steps until a
test shows that edits work on Windows and salon learns of each changed path in time.
The driver uses that event to tell an agent's edits from a tool's writes.

## What ran

On Windows, Codex CLI 0.178.0-alpha.5 ran in a disposable git repository with a
private `CODEX_HOME`. A local Responses server took the place of the model. It
recorded the tools and schema in each request and returned scripted calls, then a
pass. The real `McpToolServer` registered an `IStepTools` that recorded calls and
returned a short reply. No build or test command ran through those calls.

The command was `codex exec --json --ephemeral --ignore-rules -m gpt-5.5
--sandbox workspace-write --output-schema <schema> -`. The prompt went to standard
input. The schema was the closed object with one required field, `verdict`, either
`pass` or `fail`, used for Claude Code. The private configuration included these
settings alongside the local model provider.

```toml
approval_policy = "never"
project_doc_max_bytes = 0
web_search = "disabled"

[features]
shell_tool = false
goals = false
hooks = false

[agents]
enabled = false

[mcp_servers.salon]
url = "<address from Register>"
bearer_token_env_var = "SALON_MCP_TOKEN"
enabled_tools = ["build", "test", "send_report"]
default_tools_approval_mode = "approve"
required = true
tool_timeout_sec = 660
```

Use the names offered for that attempt only. Supply the temporary token through
the environment. Set the tool time above the request's allowance, including its
queue wait. The example values belong to the experiment.

## Observations

- A marker in the repository's `AGENTS.md` was absent from the model request.
  It appeared in the control with a positive document allowance and the shell on.
  This checks one source of instructions. Project configuration, skills and the
  person's sign-in still need separate checks.
- With the shell on, the request offered `exec_command` and `write_stdin`. With
  it off, neither appeared. No dedicated text reader, directory listing or file
  search appeared. Check deferred tools with a live model before adding new ones.
- With fallback model metadata the request showed exactly the three selected
  salon tools under `mcp__salon`. The bundled model used tool search. In both
  cases the scripted calls reached salon with the server approval setting above.
  Salon received `build`, `test` with selection `Example` and `send_report` with
  empty findings. The replies reached the next model requests.
- Without that approval setting all three calls failed even though the process
  exited successfully and returned a pass. Read each tool outcome. A warning can
  also appear as an item of type `error`. Check its severity.
- The schema reached the model request. The final message held the scripted JSON.
  The completed turn reported 400 input and 40 output tokens for four replies
  of 100 and 10. Count the total once. Check missing and malformed verdicts in
  the adapter. A valid fail is an answer.
- The fallback model lacked `apply_patch`. The bundled model offered it with the
  shell off. In the fresh home the patch was refused as read-only despite
  `workspace-write`. With `windows.sandbox = "unelevated"` the attempt stalled
  beyond 35 seconds. The sample stayed unchanged. A sandbox helper outlived the
  CLI and had to be stopped. Exercise process tree cancellation on Windows.

## Live review, 16 December 2026

The ChatGPT account refused the explicit model used in the local experiment.
Both completed reviews used the CLI's default model, low reasoning effort,
`--ignore-user-config`, `--ignore-rules`, `--ephemeral`, `--sandbox read-only`
and `features.shell_tool=false`. The prompt asked for the old and new expressions
and a failing input from the source contract. It supplied only the diff path.

With only `send_report` from salon, the reviewer found no way to read text.
It sent an `unverified` finding and returned `{"verdict":"fail"}`. The model
could still see plugin resources. Ignoring user configuration did not isolate it.

For the repeat, apps and plugins were disabled too. A temporary copy of the MCP
server offered `list_files`, `read_file` and `search_files` over an in-memory
copy of the two source files and the scratch diff. The reviewer listed files
and read all three. It did not call search. The server received a `to fix`
finding and the final answer was again `{"verdict":"fail"}`.

The reviewer found that replacing `fits(len(batch))` with `fits(len(batch) + 1)`
rejected a valid batch of 37 and accepted an empty batch. Running the example
confirmed both. The fixture files stayed byte-for-byte unchanged in both runs.
Neither event stream showed a shell command. These trials checked delivery to
a recording step tool. They did not exercise the driver's handling of reports.

## Live reviews through the driver, 16 December 2026

A temporary provider connected the driver to two live CLI reviews. The repository,
author and checks were simulated. The driver built the prompts, served the new
file tools through MCP and kept the reports. The CLI ran read-only with shell,
apps and plugins disabled. Only the three readers and `send_report` were enabled
on the salon server for these calls.

Both reviewers found the dispatch policy with `search_files` among a hundred
other documents. They read the diff, source and `docs/policy.md`, outside the
author's write scope. The extra item in the count drew a `to fix` finding for
the empty and 37-item batches and a fail. The clean simplification passed and
reached the gate. Neither review changed the working copy.

## Author and reviewer through the adapter, 16 December 2026

On the configured Windows sandbox the CLI announced a change before it wrote
anything. After 40 seconds the process tree was stopped. The file was unchanged.
Salon now keeps the CLI read-only and serves `edit_file` to a writable author.
The same queue serialises edits and build calls. Salon records a changed path
after an edit succeeds. A provider requests the tools with `NeedsFileTools`.
The working copy supplies context regardless of write rights. The limits are
in `manual/workflows.md`.

The adapter ran the direct workflow with a live author on `gpt-6.2-sol` and
a reviewer on `gpt-6.1-sol`. The repository and commands were simulated. The
author read the policy, simplified dispatch and read the result. Salon recorded
the changed file, committed the change in the simulation and received reports
and usage for both steps. The reviewer passed it and the task reached its gate.
An offline executable exercised cancellation, timeout and a queue wait. A
Windows junction refused both creating and changing files through it.

## Next checks

1. Compare a small set of review probes with the existing baseline. Check a
   real allowance stop when one occurs. The adapter recognises a usage limit
   but has no reset time for it.
2. Consider separate model maps and weights for repositories that switch
   providers. For now each task uses the repository's model ids as given.
3. Add conversations separately. Verify isolation and recovery of a lost
   session before offering resumption.
