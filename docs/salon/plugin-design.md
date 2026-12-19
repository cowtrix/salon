# Composing salon with plugins

Design proposal for future plans. The [manual](manual/architecture.md) describes salon today.

## What the person can do

Choose how a repository works. Start with salon as it comes, borrow a way of working
from another repository, or assemble one. Ask why a step runs, see what would change
if a plugin were removed and try a different arrangement on a few cases before adopting it.
Someone content with salon today need never open the plugin list.

Take the idea of named profiles and contributions from [Cordis](https://cordis.run/en).
Apply it to the organisation of work. A person should be able to bring a practice such
as visual review into a repository in one decision. They should also be able to inspect
each part of that practice and replace the parts that do not suit them.

### A first example

The person asks the Desk to have changes to the page reviewed visually. The Desk proposes
the **Visual review** plugin. The person opens the proposal and sees:

- It applies to work declared to touch the page. The proposal shows which of the
  repository's workflows it can adapt and an example of the resulting steps.
- An author supplies the scenes to look at. Salon builds the page. An independent
  reviewer uses `look` and reports what they saw. Pictures appear beside the verdict.
- The reviewer needs permission to start the mock page and a browser. The proposal
  shows the extra review turn, its spending allowance and what happens if the build fails.
- Work already approved keeps its terms. The person can try the workflow on an eval
  case, change the scope, apply the proposal or decline it.

Later, selecting the review shows which plugin supplied it, which profile enabled it
and which rule matched. Disabling it previews the workflows that would change. Old
verdicts and pictures remain readable. This whole journey is the first useful test
of the design. A list of installed packages alone would answer few of these questions.

## What belongs together

A **plugin** supplies named contributions. Its **manifest** describes them before any
of its code runs. A **profile** selects plugins and settings. The **composition** is
the result of resolving that profile for one repository. It includes an explanation
of every choice. The page, commands and Desk read the same result.

| Contribution | What someone might supply | What salon must still decide |
|---|---|---|
| Workflow, role or text | A visual review with a bounded return to the author | Whether the workflow is valid and the reviewer independent |
| Agent or Specialist | A maintainer for a part of a repository | When it may act, what it may read and what it may spend |
| Tool, check or adapter | A browser tool, a test command or another model provider | Whether this step may use it and how its result is recorded |
| Policy | A further approval for a release | Whether all required approvals have been given |
| View or action | A gallery beside the review | What the viewer may see and whether the action is allowed |
| Eval | Cases where a page change breaks keyboard use | Which composition ran and what evidence it produced |

These are possible families of contributions. Introduce a contract when a real example
needs it. Start with workflows and roles. A plugin can contribute several things, and
one contribution can use another plugin's tool. Give each a stable name qualified by
its plugin so two plugins can both offer a role called Reviewer.

### What stays in salon

Make built-in features explain themselves in the same terms as additions. Some entries
will be required. Show why they cannot be switched off. The following responsibilities
stay with salon even where a plugin supplies a choice.

- Salon validates the final workflow, keeps authors apart from their judges, enforces
  protected paths and write rights, runs checks and honours gates (SAL-CN-10).
  A contribution can add a requirement. It cannot waive one imposed above it.
- Salon owns the task log, derives state from it and decides which transitions are
  legal. A plugin may request an action through the same commands as the page.
- Salon enforces limits, claims and plan budgets (SAL-CN-4, SAL-CN-6, SAL-CN-13).
  An extra review draws on the same budget. A profile cannot grant itself more.
- The person controls adoption. The Desk can propose a change. An agent writing a
  plugin in a worktree gains no rights by doing so.

## From a profile to running work

### Resolve once for each proposed change

1. Read the available manifests as data. Each declares its identity, revision,
   supported contract versions, requirements, contributions, settings and requested
   access. Keep the source and a digest of the contents. Never load code to list it.
2. Start with a shipped profile equivalent to salon today. Allow one named parent per
   profile, then explicit repository choices. For example, a game profile could extend
   engineering with an editor and performance checks. A repository could choose its
   editor version. Show inherited values and where each was changed.
3. Resolve requirements by name. Report a missing requirement or a cycle with the
   chain that caused it. For a choice that admits one supplier, require an explicit
   selection. For ordered additions require an unambiguous order. Never let discovery
   order decide which review runs or which tool wins.
4. Expand contributions into salon's existing definitions. Validate the combined result,
   including repository workflows and workflows assembled for one task. Explain a
   refusal in terms of the contributing plugins and the affected work.
5. Compare the candidate with the active composition. Show added and lost capabilities,
   affected dependants, changes in access and spending, and a before and after workflow.
   A change to a dependency counts even when the profile text stays the same.

For example, removing the browser while keeping Visual review leaves an unmet
requirement. Offer to remove both or choose another compatible tool. Leave the working
composition alone until the person accepts a valid replacement.

### Apply a decision

Keep available, selected and authorised distinct. A repository can recommend a profile
in version control. Checking out a branch must never install software or grant access.
Keep machine approvals outside the checkout. Bind approval to the repository, the
reviewed contents and the access requested. Keep credentials out of manifests and logs.

Apply the preview only if both the active revision and the candidate still match it.
Otherwise show a fresh comparison. Publish the complete revision in one operation so
the server and a command starting at the same time each see a complete composition.
Record who approved it and what changed. Reverting selects an earlier composition
through the same checks. It cannot undo actions already taken.

### Continue work across changes

Separate the terms of the work from the software carrying it out.

- **Task.** Keep the validated `workflow.json` and step rights. Save the resolved
  inputs needed later, such as role texts, tool contracts and check definitions,
  with their origins. A digest identifies those inputs but cannot recover them.
  Do not reassemble a running task from today's profile.
- **Plan.** At approval (SAL-CN-7), retain the composition used to make future tasks.
  Resolve each task against it when its step is ready. This leaves room to design
  the task then. Changing the composition for unstarted steps would need an explicit
  extension to plan changes (SAL-CN-11). Until then, keep the approved one.
- **Build.** The [build in use](manual/installing.md) continues the work. Record the
  build and actual adapter revisions used for each attempt. A compatible implementation
  can service the saved contract. Never select an old executable from a task record.
  If the build cannot read the record, name the file and writer and write nothing.
- **Access.** Check current authority at use. Disabling a plugin for new work differs
  from revoking access. Show affected tasks before revocation. If a required tool is
  unavailable or forbidden, stop before using it and say what needs restoring.
  Never silently omit the check or substitute a more powerful tool.

Keep a plain account of each result readable without the plugin. Existing tasks and
plans without composition records need an explicit compatibility path. Preserve their
existing behaviour and say when the origin is unknown.

## How to build it

Use the existing boundaries in [Architecture](manual/architecture.md).

- **Core** takes definitions as values and resolves, compares and validates them without
  I/O. Keep the explanation beside the resolved choice. Reuse workflow validation.
- **Engine** reads definitions, stores approved revisions and supplies the resolved
  inputs to the driver and plan scheduler. Each process can recover them from records.
  An in-memory list in the server would be lost when the server closes.
- **Registrations** connect named implementations to provider and source control
  abstractions. Start with adapters shipped in the build. Keep concrete types out of
  Core and Engine.
- **Host and CLI** expose the same inspection, preview and apply operations. Host reads
  and asks Engine to act. Give the Desk inspection and proposal tools only.
- **UI** offers a repository's plugin list and follows a contribution back to its
  source from the selection in the column. Add facts and actions to the world shared
  by the list and plane. Leave placement to each skin. Use a standard result view
  when a richer presentation is missing. Follow [layout](styles/layout.md).

Start with declarative bundles. Treat a check that names a command as a request to
execute code, even when written in data. For external tools, design isolation, access
to files and network, cancellation and clean-up before admitting third-party programs.
An in-process .NET extension has the authority of salon itself. Keep these implementations
with the trusted build until there is a separate decision about distribution and trust.
The first release needs neither a public registry nor live replacement of loaded code.

## Suggested sequence of plans

Each row is a possible plan with an outcome someone can verify independently. Split a
row further where it changes several durable formats or crosses several approval points.

| Plan | Depends on | Evidence to ask for before moving on |
|---|---|---|
| 1. Explain the present system | Existing salon | A command traces a real step to its workflow, role, tools and rights. Compare the description with what the driver actually gives the step. Existing repositories need no edits. |
| 2. Resolve profiles in preview | 1 | The shipped profile reproduces current decisions. A second profile changes a review. Reordering discovery changes nothing. A conflict explains both sources. |
| 3. Keep approved work usable | 2 | A newer build continues an older task and starts a later plan step after the profile changes. Unreadable records stay untouched. Revoked access stops the affected action. |
| 4. Adopt a repository profile | 2, 3 | The person previews, applies and reverts a declarative bundle. A stale approval fails. Concurrent starts see either complete revision. A checkout alone grants nothing. |
| 5. Inspect and manage from the page | 2 for inspection, 4 for changes | From a review the person finds its supplier and can see the cost of removing it. The command and both skins agree about the result. |
| 6. Deliver visual review | 4, 5 | On a real page change, one choice adds the review and its evidence. Unrelated work is unchanged. Removing it leaves past evidence legible. |
| 7. Let the Desk propose improvements | 6 | Compare two compositions on the same eval cases. Show failures, cost and human interventions. Declining a proposal leaves the repository unchanged. |

Run the resolver alongside today's selection first. Investigate differences before
letting it choose anything. Switch one family at a time, then retire each old selection
path once the default agrees. Keep a way to inspect and repair a broken profile from
the command line even if the page cannot load it.

After the visual review trial, decide which boundaries deserve widening. A second
bundle for a different domain should reveal what was peculiar to browser work.
Alternative agent organisations, new skins, external distribution and a marketplace
can each proceed on their own merits.

### Questions for the first plans

- Which choices are made at repository load, plan approval, task start and each attempt?
  Trace one built-in workflow, one repository workflow and one assembled by the Desk.
  Use the answers to decide what must be saved and what must be checked afresh.
- How should a rule for page work handle a task whose permitted paths are broad and
  whose actual edits are known only after authoring? Decide before promising coverage.
  Keep the order of a running workflow fixed.
- Which records must travel with a repository, and which belong to a machine? Specify
  how a second machine obtains the same definitions and asks for its own permissions.
- What evidence makes a changed adapter compatible with an approved contract? Define
  tests for each family before allowing substitution.

The first plan should leave us able to explain a task from the records salon already
has and to identify the gaps. That gives the later plans a concrete basis for deciding
what a plugin must declare. What it found follows.

## What a profile must explain

The first plan added [`salon explain`](manual/architecture.md#explaining-a-step). This records
what it could and could not recover, as a profile comparison will need the same facts.

### What the three workflow paths retain and lose

All three save the validated workflow as `workflow.json`: its id, loops and steps, with each
step's kind, role text, inputs, write scope, checks, rights and models.
`StepExplanationTests` starts one task by each path.

| Path | Retained | Lost |
|---|---|---|
| A built-in name | the built-in's id; each step's library step; the role text as that build had it | that a built-in was chosen. A repository file may declare the same id |
| A repository file or path | the id the file declares; the role text as it was at the start; a library step only where the file names one | the name or path given, the file's contents as written and its revision |
| A Desk assembly through `Assembly.Build` | that it was assembled; the id `assembled`; each step's library step; the territories each author names and the write scope they expanded to | the document given to `Assembly.Build`, and which paths each territory stood for |

`A_name_selects_the_built_in_and_a_path_the_file_of_the_same_id_and_the_id_proves_neither` shows
that a saved id proves no source. In
`A_source_changed_or_deleted_after_the_start_changes_only_what_follows_today` the saved role
outlives its file. An assembly had no source file to lose, but what it was made from is still
gone.

### The gaps, and when each choice was made

| Gap | Choice made at | A comparison needs | Known only at an attempt |
|---|---|---|---|
| Where the workflow and its role texts came from | workflow selection | the kind of source, the name or path, the contents and the build | no |
| What an assembly's territories and checks stood for | workflow selection, and held to the settings again at task start | the territories' paths and the repository's checks | no |
| Protected paths | each time the process driving the task loads `salon.json`, at task start or on resume; applied at calls and at an attempt's end | the protected paths of the settings and the build, and whether the task drafts a Specialist | which settings that process had loaded |
| A Specialist's authority | task start, then each time the driver judges it, from the grant as it then stands | the grant, the plan's territory and the protected paths | the grant at that moment |
| Commands, web reading and address requests | attempt start, from the settings the driving process loaded | the configured commands, what web reading offers, the step's rights and scope | which settings that process had loaded |
| Provider capabilities and where tools are served | attempt start | the provider and adapter, and whether salon has a tool server | both |
| The tools offered | attempt start | every input above and those below | yes: the request itself |
| Whether a request went out | attempt start | nothing for a profile | yes |

A comparison can also use what is already recorded: the saved step, the task's description, its
plan's steps and territory, and the models pinned at task start. Which model was requested is
recorded for each start, and which ran only where the provider reported it. Which attempt it is and
whether the task already has a name exist only once it runs, so a comparison would need to show the
result for each value. `ToolsToday` does not show that. For a step not yet started it tries attempts
1 and 2, and where they differ it leaves naming undecided. It reads the name from the log as it
stands. Calls and refusals are recorded by tool name at the call, and neither gives the offer.

### A worked comparison

`StepToolAccountTests.Eligibility_today_is_what_reaches_the_provider` runs the real driver with a
provider that captures each request. This is its first attempt of `write` under the
`CallsTools` capability alone.

Known inputs:

- An assembled workflow. `write` is the library's `implement`, in the territory `code`
  (`src/**`), with `web-read` of `docs.example.com`. A check and a review of `write` follow. The
  assembled document ends with a gate, which `Driver.StartAsync` drops for a task of a plan, so
  the saved workflow ends at the review.
- A task for plan step `TST-PL-1a`, described as `Carry on from TST-TK-99.`
- The plan `TST-PL-1`, approved with the territory `src/**`, which `TaskStarted` records. The
  driver and `ToolsToday` put it in place of the step's own write scope
  (`Workflow.WithinTerritory`). The two are equal here, but a comparison needs the plan's: the
  write scope decides `delete`, the checks, `plan_step` and address requests.
- Settings that offer that host for web reading, with a limit of 5 fetches.
- Attempt 1 of a task with no name, and a provider that calls tools and needs no file tools.

Eligibility computed today:

| Condition | Holds | Inputs | Tools |
|---|---|---|---|
| The step's kind, and its write scope from the saved step and the task's start | | records | `delete`, `cannot_do`, `describe_change`, `send_report`, `report_friction`, `post`, `read_board`, `withdraw_post` |
| Naming | yes | records | `name_task` |
| Checks, and project commands | yes | records, and the repository's settings | `build`, `test`, `report` |
| Plan steps | yes | records | `plan_step` |
| Cited logs | yes | records | `read_log` |
| Web reading | yes | records, and the repository's settings | `fetch` |
| Questions, drafting, address requests, file tools | no | records, settings and the build | none |
| Transport | yes | this build's provider | the list is carried |

The list that reached the capturing provider. The test asserts these names, in this order, and
holds the list equal to the eligible one:

```
delete, build, test, report, name_task, cannot_do, describe_change, plan_step,
send_report, report_friction, post, read_board, withdraw_post, fetch, read_log
```

The test also asserts that the second attempt's list is the same without `name_task`, and that
under a provider with no way to take tools every list is empty, though the step's other conditions
still hold.

## Proposals: records that would close the gaps

None of these exists. Each would be a new record for a later plan to design. Older tasks would
stay unknown, and none should hold credentials or an endpoint's secret.

- At task start, the workflow's source: built-in, file or assembly; the name or path given; a
  digest of the contents; for an assembly, the document and the territories' paths.
- Whenever a driving process loads settings, the parts that decide a step's rights and tools:
  protected paths, commands, web reading and address requests.
- At each attempt start, the names of the tools the request carried, the provider, its
  capabilities and the adapter's revision, and whether the tools were served at an address.
- When the driver judges a delegated task, the grant it judged by.
- When a request is handed to a provider, that it was.

## What the preview found

The second plan added [`salon profile preview`](manual/architecture.md#previewing-a-profile). A trial
profile can change the model of a review, and nothing takes effect. This records what that showed and
what it left open. The tests named here run salon's code inside the test process, those of the
comparison on a simulated repository. None runs a built `salon` on a real repository.

### The default comparison

`ProfilePreviewTests.The_default_profile_agrees_with_what_the_driver_requests` compares the shipped
`default` with the requests a capturing provider received from the real driver. For each step that
runs on a model, the model id requested equals the id on the ordinary side and on the candidate side.

It does so for six cases:

| Case | Workflow |
|---|---|
| a built-in | `direct` |
| a role default | `direct`, with the repository's default for `review` |
| step models | `direct`, with a choice for `review` |
| a repository file | a copy of `direct` under its own id |
| a repository file with a built-in's id | a copy of `direct` under the id `reviewed` |
| an assembly | one built by `Assembly.Build`, handed over as a value and not read from a file |

It compares model ids only. It says nothing about provider, weight, rights, write scopes or tools, about
other built-ins, or about a task of a plan.

`default` supplies no overrides. With none, `ProfileComparison.Apply` returns the workflow it was given,
so no copy is made and the two sides describe one value. Agreement shows that going through the
resolver changes nothing. It does not show that applying a choice to a copy changes nothing else, and it
does not show that today's choices, such as role defaults and step models, could be expressed as a
profile's contributions.

A changed review has its own test,
`A_changed_reviewer_is_the_only_difference_and_runs_as_the_same_choice_written_by_hand`. There the
candidate's model ids equal what the driver requests when the same choice is written into the step
models.

### What is missing

- A contribution is one model choice for one existing review (`PluginDeclaration`). Roles, steps, order,
  checks, rights and gates cannot be supplied. Ordered additions are not designed.
- The comparison is kept in memory. No record of it is written.
- Each declaration has a digest of its own, and no digest covers the selection as a whole. A digest
  covers the ids a declaration names, not the contents behind them: a profile's covers what it lists
  in `enable`, a plugin's what it lists in `requires`, and neither covers those plugins' own fields
  (`PluginDeclaration.Canonical`, `ProfileDeclaration.Canonical`).
- The workflow is named by its built-in name or path only. `salon.json` is named only where something
  is wrong: it is missing, cannot be read or is not valid, a side is refused, or the sides differ where
  no plugin asks. A successful preview does not name it. Neither has a digest. So two outputs cannot
  show that they had the same inputs (`ProfileCommand.Run`, `ProfileCommand.Sources`).
- A refusal of the profile itself, such as a conflict or a missing plugin, names each declaration and
  its file, but gives no revision or digest (`ProfileCommand.Unresolved`).
- A trial profile's revision is the document's version. A plugin's revision is whatever its document
  says, and nothing holds it to the contents.
- Some faults in `salon.json` are reported without naming the setting. An empty entry in `protectedPaths`
  is one: the output says only that the file is not valid (`SalonJson.ParseConfig`,
  `ProfileCommand.Place`).

### What a later comparison would need to keep

To repeat a comparison, or to rely on one later, a plan would need these. It designs the record. A
digest identifies contents, but cannot recover them.

| Input | Does preview have it? | Is it shown? |
|---|---|---|
| The workflow as parsed, with role texts, step models and assignments | in memory | in part: each step's kind, judged steps, model, checks, write scope, rights and gate. Not role texts, inputs or loops |
| The workflow's source | the built-in's name or the full path. Not the file's bytes | the name or path, with no digest |
| The settings that decide binding and the start's checks: models, weights, role models, territories, checks, rights and protected paths | the parsed `salon.json`, in memory | only their effect on the steps. The file's name or path, only where the file or a side is at fault, as above |
| The provider | the one `salon.json` names | beside each mapped model. What the provider can do is not asked |
| The fields of every selected declaration | in memory, between the edges and the choices | in part: each changed step's new model, not the whole declaration |
| Each declaration's source, revision and digest | yes | yes, except where the profile is refused |
| The edges between declarations | yes, all of them (`ProfileResolution.Edges`) | one shortest chain for each change. For a conflict, every route to a supplier |
| The build, which gives the built-in workflows, the built-in rules and the encoding behind a digest | it is the program running | no |

### Facts apart from authority

**Facts about definitions** are what a declaration says, where it came from, its digest, and what it
would change. A valid comparison adds that the candidate would pass a start's checks under the settings
just read.

**Authority to use a definition** is who approved it, for which repository, for which contents and
access, and whether that approval still holds.

Preview establishes only facts. A valid preview approves nothing. Nor does a matching digest, or a file
in a checkout. No approval of a profile or a plugin exists today. Its design is left to the later plans.

### A dependency changes and the profile does not

Each plugin supplies one review choice, and two may not supply the same step. So a profile that selects
two plugins needs a workflow with two reviews. Suppose a workflow file whose reviews are `review` and
`final-review`, and this trial:

```json
{
  "version": 1,
  "plugins": [
    { "id": "house", "revision": "1", "requires": ["careful"],
      "review": { "step": "review", "model": "other" } },
    { "id": "careful", "revision": "1", "requires": [],
      "review": { "step": "final-review", "model": "other" } }
  ],
  "profiles": [
    { "id": "second", "parent": "default", "enable": ["house"] }
  ]
}
```

`second` enables `house`, which requires `careful`. Then only the model of `careful` changes, from
`other` to `third`. Its revision stays `1`. Assume that `other` and `third` are mapped to different model
ids, and that neither is the model of an author or of a review as ordinary selection has it.

| | Before | After |
|---|---|---|
| Digest of profile `default` | `D` | `D` |
| Digest of profile `second` | `S` | `S` |
| Digest of plugin `house` | `H` | `H` |
| Digest of plugin `careful`, revision `1` | `C1` | `C2` |
| `review`, proposed | `other` | `other` |
| `final-review`, proposed | `other` | `third` |

The letters stand for digests. `ProfileResolverTests.Changing_a_required_plugin_changes_only_its_own_entry_in_the_trace`
holds the trace: the required plugin's digest changes under the same revision, and the profile's lineage,
the edges and the requiring plugin's entry do not.

The rest is reasoning from `ProfileComparison` and `ProfileCommand`; no test runs this example. Both
runs report a changed model at `review` and at `final-review`, and succeed. The second shows `third` as
the new model of `final-review`, and `C2` beside `careful`. The chain stays
`profile 'second' -> plugin 'house' -> plugin 'careful'`. The old model is still the ordinary one, not
`other`: preview compares with ordinary selection, never with an earlier preview. Someone who checked
only the profile's digest would miss the change. Had `third` been the author's model, the proposed side
would have been refused.
