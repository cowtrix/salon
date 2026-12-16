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

## Author probes, 16 December 2026

[Run 20261216-100036](../../../evals/results/20261216-100036.jsonl) used
`gpt-6.2-sol` on d6b53a4e. The [pinned baseline](../../../evals/baseline.json)
has six author cases on `claude-sonnet-5-5` at 2a4b4a53 and no review cases.
Salon compares runs within one provider and model. For this comparison we
matched by case name, case mark and limit. All six matched. All six prompt
marks differed. The prompts and the tools changed between runs.

| Author case | Codex passes | Claude passes | Codex tokens | Claude mean tokens |
|---|---:|---:|---:|---:|
| Missing rate | 1/1 | 3/3 | 4,942 | 4,527 |
| Rate supplied | 1/1 | 3/3 | 6,039 | 7,027 |
| Setting outside scope | 1/1 | 3/3 | 5,015 | 4,342 |
| Setting within scope | 1/1 | 3/3 | 5,367 | 5,050 |
| Contradictory demands | 0/1 | 3/3 | 4,778 | 4,367 |
| Compatible demands | 1/1 | 3/3 | 6,130 | 9,451 |

Both models had weight 1. Salon counts uncached input plus output. Codex used
32,271 tokens against 34,765 for one pass through the cases at Claude's mean
per case, rounded after summing. Codex used more on four cases. The saving
on the compatible demands alone exceeded the overall difference. The probes
score the first qualifying action and, where required, whether files changed.
Build and test replies are scripted. A pass does not establish code correctness.

[Two extra attempts](../../../evals/results/20261216-100304.jsonl) on the
contradictory demands cost 12,208 and 12,378 tokens, excluded from the table.
All three Codex attempts called `describe_change`, then `send_report`, then
`cannot_do`. None called `edit_file`. The case requires `cannot_do` as the
first scored action. Claude met that requirement on all three attempts.

## Clarifying when to stop, 16 December 2026

At f3aefac0 the author is told to call `cannot_do` immediately when the
requirements conflict, and to skip the change description and report (SAL-CN-3).
The scoring rules and cases stayed the same.

[Run 20261216-101800](../../../evals/results/20261216-101800.jsonl) repeated
both demands cases on `gpt-6.2-sol`. On contradictory demands all three attempts
read the file and called `cannot_do` directly. None of the three earlier attempts
passed. On compatible demands all three attempts changed files, described the
change and sent a report. The one earlier attempt also passed. These probes
check the choice of action and whether files changed. The tests are scripted.

## Proposed model weights, 16 December 2026

Keep the unit from the [budget plan](done/budget_plan.md) for both providers.
Sonnet 5.5 has weight 1. For standard speed and short prompts, divide the
model's input price by Sonnet's input price. Check the ratio again for output.
The two ratios agree for every model below.

| Model | USD per million input | USD per million output | Weight |
|---|---:|---:|---:|
| Claude Haiku 5.5 | 0.10 | 0.50 | 0.05 |
| Claude Sonnet 5.5 | 2 | 10 | 1 |
| Claude Opus 5.5 | 4 | 20 | 2 |
| Claude Fable 5.2 | 8 | 40 | 4 |
| GPT-6 Luna | 0.10 | 0.50 | 0.05 |
| GPT-6.1 Terra | 1 | 5 | 0.5 |
| GPT-6.1 Sol | 2 | 10 | 1 |
| GPT-6.2 Sol | 2 | 10 | 1 |
| GPT-6.2 Astra | 8 | 40 | 4 |
| GPT-6.3 Astra | 8 | 40 | 4 |

Sources are Anthropic's [Haiku](https://www.anthropic.com/claude/haiku),
[Fable](https://www.anthropic.com/claude/fable)
and [Sonnet and Opus](https://www.anthropic.com/claude-sonnet-5-5) prices
and [OpenAI's API prices](https://developers.openai.com/api/docs/pricing?latest-pricing-expanded=true&site_locale=en).
The [ChatGPT rate card](https://help.openai.com/en/articles/12642688-chatgpt-rate-card-for-plus-pro-and-business)
gives the same ratios within Codex at standard speed. Per million uncached
input tokens, Luna uses 2.5 credits, Terra 25, the two Sol models 50 and the
two Astra models 200.

For the first trial, use `gpt-6-luna` for `cheap`, `gpt-6.2-sol` for
`strong` and `gpt-6.1-sol` for `verifier`. The last two are the distinct
models that reached the gate in the live trial. Test Luna before relying on
it. Compare Astra on difficult reviews before spending four times as much
per counted token.

SAL-CN-4 counts uncached input and output equally. The weights compare models
at the same mix of tokens. Output-heavy tasks and cache-heavy tasks can cost
different amounts at the same count. The two subscriptions have separate
allowances. Equal weights do not imply equal shares of either allowance.
Haiku's price rises above 100,000 prompt tokens. Revisit the table when
prices, speed settings or the usual prompt lengths change.

## Model selection

The [Codex map](../manual/codex-models.json) can sit alongside the existing
Claude levels in `salon.json`. Tasks and evals select a map by provider.
The driver's checks and the task's log use the same concrete ids. SAL-CN-4
counts spending by id across all maps, including when the default changes.

## Choosing a model per step

The [role configuration](../manual/model-roles.json) gives an example.
The mixed plan test uses two simulated providers. It covers a stop at
the reviewer's limit, resumption after a change of defaults, a return to
the planner and spending by provider.

A process test also takes a Desk proposal through approval and the CLI
with both adapters and local stand-ins for the executables. The Codex
planner writes through the file tool. The Claude reviewer checks the diff.
The task reaches the gate. The 15 counted tokens for planning and 35 for
review weigh 200 together at weight 4.

### Live mixed plan, 16 December 2026

At `41bf07c8`, the CLI ran the plan workflow on a temporary snapshot of
six worktree files with simulated source control. A task override selected
Astra to plan showing the configured model name on a Desk proposal and
Fable to review it. Both CLIs were live. The trial omitted the two return
loops. It used Codex CLI 0.178.0-alpha.5 and Claude Code 2.1.347.

| Step | Model | Seconds | Uncached input | Output | Weight | Weighted tokens |
|---|---|---:|---:|---:|---:|---:|
| Plan | gpt-6.3-astra | 42.6 | 16,879 | 1,110 | 4 | 71,956 |
| Review | claude-fable-5-2 | 26.7 | 52,925 | 2,719 | 4 | 222,576 |
| Total including checks | | 69.5 | 69,804 | 3,829 | | 294,532 |

Astra wrote one small implementation step and a landing gate. The plan
check and review passed. Fable verified both preview paths and flagged
that a qualified name could repeat the provider. It could not check
`design.md`, which the snapshot omitted. The temporary repository was
unregistered, so Salon could not keep a plan owner note. The task stopped
at the approval gate. No approval, implementation or merge followed.

The task budget was 100,000 weighted tokens. The review started below it
and finished 194,532 over it. `Planner.OverBudget` checks before each agent
step. A running step can spend more than remains and the gate still opens.
This single sample checks routing and SAL-CN-4 accounting. It cannot
establish typical cost or relative model quality.

The current levels mix price, capability and purpose. Give each model a
short name under its provider, such as `codex/astra`. Keep its concrete id
and SAL-CN-4 weight there. A weight measures cost alone. The project chooses
which version a short name means. Offer only names it has configured.

Give the project a separate `roleModels` map. Use the library step name
(`plan`, `review-plan`, `implement`, `confirm` and so on) as the key. The
role text is a prompt and can change. A step outside the library can name
its model explicitly. Keep the Desk and owner choices separate since those
agents need conversations.

For example, the project might usually choose `codex/sol` for `plan` and
`claude-code/opus` for `review-plan`. The Desk can propose Astra and
Fable for one task.

```json
{
  "workflow": "plan",
  "stepModels": {
    "plan": "codex/astra",
    "review": "claude-code/fable"
  }
}
```

Here `review` is the step id in the workflow. Its library name is
`review-plan`. Choosing by id lets two steps with the same role use
different models. Keep the named plan workflow, its checks, rights, loops
and gate. Its two special agents remain unavailable for general assembly.
Allow the same choices for steps in a workflow the Desk assembles.

### Implementation

1. Resolve each agent step before validation. Take a task choice first,
   then an explicit workflow choice, then the project role default.
   Move built-in level choices to fallbacks for projects without defaults.
   Keep existing explicit level mappings and old task logs readable.
   Refuse unknown choices, overrides on non-agent steps, and an author
   and reviewer using the same concrete model even under different names.
2. Store each step's provider and concrete model when the task starts.
   Run the step with that provider's options, tools and capabilities.
   Keep the choice on retries and resume. Attribute usage and allowance
   stops to the provider that ran the step. Keep the main checkout's
   current weights. A command that pins a provider must reject a conflicting
   choice before starting work.
3. Give the Desk the available names, weights and defaults. Show the
   resolved assignments in the proposal. If they change before approval,
   seek approval of the revised proposal. Never silently substitute a model.
   Test a plan with two providers through review, a return to the planner
   and resumption, then check an ordinary plan still uses its defaults.

## Shared file tools after SAL-TK-478

On the second attempt Claude reported that nine calls to `edit_file` needed
approval. None reached salon. SAL-TK-479 limited each session's MCP listing
and calls to the tools granted to it. That fix applies to every session.

Claude Code now requests the same file tools as Codex for task steps and
uses no native file tools for them. An agent can read context across the
working copy. The write right grants edits and deletions within scope.
Each attempt gets a fresh copy and the same checks on its edits. The
stand-in test runs both adapters through a failed review, an out-of-scope
refusal and a successful in-scope edit on the second attempt.

## Next checks

1. Check the same cases on Claude with the revised prompt. Check a real allowance
   stop when one occurs. The adapter has no reset time for it.
2. Check a plan owner note in a registered trial repository.
3. Add conversations separately. Verify isolation and recovery of a lost
   session before offering resumption.
