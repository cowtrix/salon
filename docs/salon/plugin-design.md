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
what a plugin must declare.
