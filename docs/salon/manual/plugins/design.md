# Composing salon with plugins

**Design proposal, 27 December 2026.** How can salon keep building itself and
`project-nova` on the same machine as both grow? Adding a feature should cost
little while it has nothing to do. Changing it should seldom make us test
everything else. Both depend on knowing what the feature can observe and change.

Start with plugins built into salon. Give each a job, state it alone may change
and a small set of ways to affect the world. Use the same boundaries to decide
when to wake it and which checks a change puts in doubt. The two decisions need
different evidence. This proposal changes no check or gate. Choosing plugins
through profiles remains deferred after SAL-PL-55.

## What belongs to this repository

Building salon is one use of a general tool. This repository proposes to
organise its own code as plugins. A repository using salon remains free to
choose its units of work, how to describe their boundaries and how to check
them. It can keep using salon without defining a single plugin or manifest.

| Who decides | Example |
|---|---|
| The repository | Which inputs a check reads and what a change might affect. Here we want to describe plugins and their contracts |
| The repository's tools | How to establish those facts. Here a Roslyn analyser might reject a dependency and a build step might calculate a revision |
| Salon as orchestrator | Which checks are required under the agreed rules, what evidence a previous run supplies and why a check ran or was carried |

The Plugins Specialist would serve this repository. Start experiments here
with ordinary checks. Before proposing a change to salon for everyone, state
the need without plugin terminology. Show the same difficulty in a repository
organised differently, what its own tools can already establish and what
salon could do once for both. Keep the existing way of working available.

For example, a documentation repository might use its link checker to find
pages affected by a moved heading. Both repositories could benefit from
knowing why an earlier check still applies. Neither needs to adopt the
other's description of a dependency.

## What costs us today

On 27 December the running server used 1.23 logical processors and allocated
about 361 MiB a second over eleven one-second intervals. Its working set averaged
888 MiB. Allocation is work even when the memory is soon free again. A separate
stack sample showed repeated work reading Specialist definitions and reconciling
activations. We do not yet know how much of the allocation that explains.

For tasks started that day, 98 successful `test` check results in salon's task
logs had a median of 852 processor seconds and a median peak of 1,246 MiB
committed across the command and its children. The corresponding figures on
25 December were 555 seconds and 1,148 MiB over 81 results. These include the
build. They describe the work that ran on a shared machine. They cannot tell
us what a single test costs or why the figures changed. [The evidence](evidence.md)
has later figures and says what enforces salon's boundaries today.

The queue shares the machine (SAL-CN-6). It cannot save the cost of work we
ask for needlessly. The first question for both the server and a check is
what could have changed its answer.

## What belongs where

| Part | Owns | May depend on |
|---|---|---|
| Kernel | Which contributions fit together, who may act, delivery of work and enforcement of limits | Stable contracts and the rules salon must always enforce |
| Plugin | One capability's decisions, private state and the meaning of its events | Values and the contracts it consumes |
| Adapter | An effect such as reading a checkout, keeping a record or starting a command | The contract it implements and the outside system |
| Registration | Which implementations this build connects and which inputs wake them | The concrete parts it connects |

Keep policy about a particular job with its plugin. The kernel need not know
when a Specialist should speak. It must know whether the requested turn is
allowed. Start with ordinary .NET references and explicit registration. A
plugin need not have a process, a loader or even a project of its own. Where
we cannot enforce a boundary inside a project, verify the larger unit.

For each plugin, write down what it offers, the inputs it reads, the state it
owns, the effects it may ask for and the checks that exercise those promises.
Include configuration, time, persisted formats and failure behaviour. Give
each shared record one writer. Other parts ask that owner for a change or read
a published view. Record who consumes each view and event.

Take dependencies by name. Use project references and architecture tests to
reject direct access around an adapter, as we already do for source control
and processes. Check the registrations too. A declaration alone cannot keep
code from reading a file. Where dependencies are hidden or discovered at run
time, include every possible consumer until we can bound them.

## How a plugin tells us what changed

A task can introduce a dependency without touching a project file. A
Specialist listening for project files would miss it. Listening for every
source edit would make the Specialist read much of the work of every plan.
Give each plugin a manifest. Have a check in this repository compare
revisions before asking an agent to investigate. Use the same description
for enforcement and for deciding which checks a change puts in doubt.

### What the repository declares

Try one committed `plugin.json` per plugin, including plugins that share an
assembly. Give it a stable identity across moves. Say which files it owns,
what it offers, the contracts it requires, the effects it may request and
the checks that establish those promises. Refer to existing build and check
definitions where possible. A declared effect grants no authority.

Here is an example for a provider after extraction. The names, versions and
format are illustrative. Salon does not read these files today.

```json
{
  "schemaVersion": 1,
  "id": "example.provider",
  "owns": ["src/**"],
  "provides": ["provider"],
  "requires": [{ "id": "provider.contracts", "contractVersion": "1.1.0" }],
  "effects": ["run-command"],
  "checks": ["behaviour", "provider-contract"],
  "revision": "…",
  "packageVersion": "1.4.2"
}
```

### Which version moves

| Field | What changes it | Who decides |
|---|---|---|
| Implementation revision | A change to the plugin's own implementation or declared inputs | This repository's tooling derives it from the contents |
| Package version | Publishing a release for consumers | The package owner |
| Contract version | Changing a promise to consumers, including behaviour with the same signature | The contract owner, with compatibility checks and review |

An internal plugin may have no package release. Where several plugins
implement one contract, name its version at the contract's source and refer
to it from each implementation. The schema version describes the file format.

When a task or plan changes a plugin, update its manifest revision with the
change. Try a digest of the ordered paths and contents of owned inputs and
the declarations that affect the implementation. Exclude the generated
revision itself. Keep the originating task, plan, commit and check results
in the run record. The same contents can recur in two different landings.
The revision alone cannot identify the toolchain or certify a pass.

Generate the revision before checking the candidate. If two tasks start at
the same revision, merge their source and resolve any competing declarations
first. Recompute the revision over the combined result and check that result
again. Never ask both authors to increment the same counter or pick one
branch's generated value. A submodule pointer names the adopted commit.
Compare the manifests at both ends of a pointer move.

### What this repository checks and what the Specialist hears

Check the change independently against the old and new ownership rules.
Account for additions, deletions, moves and shared inputs. Reject duplicate
identities, stale revisions and undeclared dependencies or effects found by
analysis. Require a compatibility assessment for a changed promise. A task
cannot hide a change by dropping a path or weakening a rule. During a trial,
report unclassified inputs and run the wider checks. Once a boundary is
enforced, require every input in its scope to be accounted for.

For each landing, show the plugin, both revisions, the originating work,
what changed in the contract, dependencies, effects and checks, and the
evidence for that comparison. Distinguish a known implementation-only change
from one the check could not classify. Keep routine changes available for a
batched review. Give priority to new or removed plugins, changed promises,
new dependencies or effects, broken boundaries and uncertain comparisons.

Today's path listeners can hear a manifest change. They cannot tell which
field changed before taking a turn. Measure how many turns that would cost
before enabling a broad listener. Try producing a report of relevant differences
in the repository's check. If other repositories also need to bring selected
findings to a Specialist, consider how salon could deliver those findings
without parsing plugin manifests. Keep a way to trace each difference back
to the landed files.

## How to enforce a boundary in C#

For each rule, name the code it covers, the dependency it permits and the
check that rejects a breach. Start with the invariants in `AGENTS.md`.
Prefer the simplest check that can see the breach. An author should learn
where the boundary is and which contract to use while building the change.

| Question | Where to enforce it |
|---|---|
| Can another assembly use the implementation directly? | Keep it `internal`. Check grants of `InternalsVisibleTo` and the public types exposed by contracts |
| Can a plugin add a reference to its consumer? | Check the evaluated MSBuild references against the permitted directions. Try `DisableTransitiveProjectReferences` to make project references explicit |
| Can decision code read the clock? | For a whole project, try Microsoft's banned API analyser. For one part of an assembly, use a Roslyn analyser that checks the resolved member and its caller |
| Can two plugins depend on each other through helpers? | Check the graph across components for forbidden paths and cycles. Compare the existing assembly metadata scanner with ArchUnitNET before adding a dependency |
| Can a new package break its consumers? | Compare its public API with the accepted baseline using .NET package validation. Run the behavioural contract suite as well |

Within one assembly, a namespace can identify the part a rule covers.
The compiler lets neighbouring namespaces use each other's internal types.
An analyser must check the references between them. Account for new files,
partial types and generated code. If any code escapes classification, widen
verification to the assembly.

For decision code, list the value operations and verified helpers it may
call. A helper that reads a clock still makes the decision depend on time.
Follow calls through interfaces to the implementations the registrations
allow. Check for shared mutable state as well as calls to outside services.
Where reflection, native code or a choice made at run time hides a dependency,
record the uncertainty. Keep the wider checks.

### First trial with Roslyn

The trial was run, on the construction that `RegisteredThingsSourceTests`
looks for in source text. It took the form of a test,
`RegisteredConstructionTests`, that compiles the sources and reads the
constructor the compiler chose, not of an analyser in the build. This compiler
check was kept, beside the whole text scan.
[The evidence](evidence.md#the-compiler-check-tried) holds the result.

Not tried: use the dependencies found by analysis to predict which suites to
run. Combine them with the files, settings and other inputs the compiler cannot
see. A clean build establishes only the rules checked. A change to a rule,
its severity, its exceptions or the analyser itself puts any pass that relied
on it in doubt. Check such changes against the previously accepted rules
and run the wider suites before accepting a narrower selection.

## How far to separate a plugin

Could we build and check the plugin in a checkout of its own, with access
only to its declared dependencies? Ask that even of a plugin we expect to
keep in salon. A plugin says what it can do. A package defines what its
consumers can use. A Git submodule pins the source revision a consumer has
chosen. Each answers a different question.

| Where the plugin lives | When to choose it | How to check the boundary |
|---|---|---|
| Inside the application | The parts usually change together | Enforce the permitted references and effects. Test the decisions on their own |
| In a package in the same repository | The contract is stable and checking the whole application is expensive | Build and check the package without the application |
| In its own repository, pinned as a submodule | Several applications use it or it changes on its own schedule | Give the package its own `check` step. Check its adoption in each consumer |

Keep the same contract through a move. The package and its consumer may both
depend on a small contract library. The package must build without reaching
back into the consumer for source, build settings, fixtures or services.
Declare any shared inputs it does need. Try the build from a clean checkout
outside the consumer's directory to catch settings inherited from above.
Keep enforcing the rules for storage and effects when the parts run together.
A pinned commit alone puts no limit on what its code can read or write.

Separate repositories give an agent a smaller task and write scope. They also
make a change across the boundary cost two reviews and two landings. Prefer
one repository while both sides often have to move together.

For a library listed with salon and
[opted in](../workflows.md#git-submodules), that cost is lower. One task of no
plan in the consumer changes both sides, and one approval lands them; the
consumer's branch of the library follows. A plan's task cannot yet do so. The
library's review moves to the merge into its `main`. Count that merge, and
how far the consumers' branches drift apart, when comparing the costs.

## When a Specialist needs a turn

The plan runner asks about turns every five seconds. SAL-TK-1051 has landed the
first part of separating what is observed from what is decided.
`SpecialistObservations` loads committed definitions once for a repository and
revision. The page and the plan runner share it and its observation of what each
Specialist holds. `SpecialistObservationRules` decides from values whether an
observation still holds and what a scan came to. A quiet look loads no definition.
It neither opens nor locks `specialists.json`, save when the observation, kept for
a minute at most, is read again. The observation grants no authority.

The [task's report](../../tasks/20261227-2347-assembled/summary.md) counted one
quiet look over two repositories with four active Specialists each, on the
simulated repository. Calls to Git went from 60 to 12 for the page and from 266
to 28 for a round of the runner. Allocated bytes went from 2,582,640 to 106,144
and from 5,116,352 to 58,960. These are counts, not a saving in processor time.

The rest is still proposed. Trace one pass from `OwnerNews.SpecialistTurnsDue`
through `SpecialistObservations` to `SpecialistActivations`. Measure files read
and time holding the lock, and the cost of a pass with new work. Then try
separating the rest of the work as follows.

1. Give the decision the definitions, current standing, outstanding work,
   feedback since its last read and the time. It returns the next state,
   any requested turn and the next time it needs attention.
2. Have the owner check that the inputs still hold under the existing lock.
   If they moved, decide again. A round with something to keep already looks
   again under the lock. Check authority at use. Keep enough information
   to retry after a crash without starting the same turn twice.
3. Wake on a relevant change or deadline. A missed notification, another
   process writing a file or a restart must not lose work. Reconcile against
   the durable inputs on start and periodically. Keep polling any input for
   which we have no reliable indication of change.

Test the whole decision with values, as the two landed rules are. Test a pause
between decision and dispatch, duplicate delivery and recovery through the owner.
Run the same storage contract against the simulation and the real adapter. Keep
a process test where it takes two processes to establish what the lock protects.

## Which checks does a change need?

Today [a check's ignores](../workflows.md#a-checks-ignores) let salon carry
a pass across changes to paths that check does not read. Try making the unit
of reuse smaller. Start with an existing project or a separately runnable
suite. Give each suite a known set of inputs and an owner.

1. Compare the candidate with the commit that supplied each eligible pass.
   Use both revisions' dependencies so a deletion, move or removed connection
   cannot hide a consumer. Include the tests, fixtures, generated inputs,
   build settings, tools and the selection rules themselves.
2. Follow changed inputs to their readers and on to their consumers. Run the
   owner's tests, the contracts it must meet and the checks of affected
   connections. Stop at a boundary only where the consumer relies solely on
   a promise we can verify. An unchanged method signature is insufficient.
3. Carry other passes under the existing ancestry, failure and rerun rules.
   With no eligible pass, run the suite. If an input is unknown, widen to
   every suite it could reach. If we cannot bound that set, run everything.
   A change must never authorise its own reduction in checks.
4. Show the reason for each decision, including the path through the
   dependencies or the earlier pass and its commit. Keep a full recheck
   available. A check that carries a pass must remain distinguishable from
   one that ran here.

For example, changing how a Specialist chooses when to speak needs the decision
tests and the checks of scheduling and delivery. A page that only draws a
given standing can keep its drawing results if the view's promises still hold.
Changing what a paused standing means reaches both the scheduler and the page,
even if the record still has precisely the same fields.

## What a package's check can establish

Take a provider adapter as a trial. In its own checkout the adapter's
`check` step builds the package, tests its behaviour and runs the contract
suite maintained with the provider abstraction. The consumer chooses which
contract and checks it requires. In salon, check that the adapter registers,
receives the intended settings and handles a turn through the real connection
between the driver and the adapter. Those are promises only the composition
can make.

[SAL-PL-92](../../plans/done/SAL-PL-92-git-submodules.md) gives us the
[two tasks for a submodule change](../workflows.md#git-submodules), for a
submodule that is not opted in. Land the library change first. Once its commit
has been pushed and fetched into the consumer's checkout, a second task moves
the pointer. Salon neither pushes nor fetches. Today the consumer's checks see
the pinned files. Reusing a check from another repository is proposed here.

For an opted-in submodule, one task of no plan changes both sides, and its
checks are the consumer's. Salon does not run the library's own checks, or
carry a check's result between the repositories. A proposal to run them in the
library's repository would let salon answer the second question below from its
own runs.

Before carrying a package result across repositories, salon would need to
answer three questions.

1. **What passed?** Keep the repository, exact source revision, resolved
   dependencies including nested pointers, contract and test suite revisions,
   check command, build settings, toolchain and relevant platform. Where the
   consumer uses a built package, identify the exact artefact checked.
2. **Who established it?** Read the outcome from a check run the consumer
   trusts. A file supplied by the package cannot certify its own contents.
   Apply the same rules about failures and reruns as for a local pass.
3. **What does this consumer still need to prove?** Check compatibility and
   run the affected integration checks on the proposed composition. If the
   parent rebuilds the source with different flags or generated inputs, run
   the affected package checks in that build too. A changed contract reaches
   every implementation and consumer that depends on the changed promise.

Where evidence is missing, stale or untrusted, run the required checks.
If the pinned source or a required check is unavailable, leave the requirement
unmet. Show the person which run supplied each pass, which inputs matched
and what remains to be checked here.

## What a change to project-nova reaches

Nova already separates build, core tests, web tests and browser tours. Take a
change to the drawing of a colony panel and a change to the simulation's rules
for what the player can see. Trace both through the actual project references,
assets, saved data and browser inputs. The first might spare the simulation
suite. The second may reach the simulation, agents, panels and tours together.
If a shared build copies an input into the browser, that copy counts too.

Nova owns those facts. Try the prediction with Nova's own build and tour
rules, without introducing plugin manifests there. Compare it with Nova's
existing path rules. If both repositories need help accounting for a previous
pass, identify the evidence each could supply before proposing a common format.

Try the same split with Nova's proposed Blazor UI library. Check a control's
behaviour in the library. After moving the pointer, check the colony panel
that supplies its data and the browser tour that uses it. To carry the
simulation results, show that the control cannot affect a simulation input.
The library's passing check alone cannot establish that.

## How we would decide

- **Measure the server first.** Replay the same changes with the same two
  repositories, then leave them quiet. Compare processor time, allocation,
  peak memory, reads and delay before a due turn starts. Also compare what each
  capability keeps in memory while it has nothing to do, and how much a
  capability reads as its log grows older. Check for missed or
  duplicate turns, including after restart. Keep the simpler polling scheme
  if the saving is small. The server figures under
  [What costs us today](#what-costs-us-today) were taken before SAL-TK-1051
  landed. No later measurement of the running server was found.
  [SAL-PL-115](../../plans/SAL-PL-115-less-memory-conversations-and-workers.md)
  plans to record the server's live memory by capability (tasks, plans,
  conversations, Specialists, page). No such figure has been recorded yet.
- **Try manifests on two existing capabilities.** Use Specialists and a
  provider adapter. Replay landed changes and compare the existing path
  listener with the manifest differences. Include an undeclared dependency,
  a file moving between owners and two tasks editing one plugin concurrently.
  Record missed changes, unnecessary turns, merge work and the cost of the
  checks. Establish what the compiler can derive before asking authors to
  maintain more fields. Keep running the full suites during the trial.
- **Predict before omitting.** For both repositories, record the selection
  before running the full checks on the same revision. Include changes to
  contracts, registrations, build files and the selector itself. Deliberately
  break a consumer across a boundary to see whether we would run its test.
  Investigate every failure the selection would have missed.
- **Try one boundary at a time.** Require an enforced dependency boundary,
  no unexplained misses and a measured saving after discovery, compilation
  and test host startup. Compare processor seconds, peak committed memory,
  queue wait and elapsed time separately. A smaller test count alone tells
  us little.
- **Compare the cost of extraction.** Keep Specialists internal. Try a
  provider as a standalone package before giving it a repository. For Nova,
  count the library check, both tasks, the pointer move and the consumer's
  checks together. Compare with doing the same work in one checkout, including
  how long the person waits for both landings.
- **Keep checking the decision.** Initially keep full checks at landing and
  the existing checks before install. If a wider run finds a missed failure,
  withdraw reuse across that boundary until we understand and cover the gap.
  A history of passing runs alone cannot establish independence.

## What remains deferred

### What we learnt from profiles

- [SAL-PL-54](../../plan-runs/SAL-PL-54/summary.md) added
  [explaining a step](../architecture.md#explaining-a-step). Keep it. It helps
  the person and the Desk distinguish recorded events from what today's settings
  would allow. A workflow id alone cannot tell us where it came from.
- [SAL-PL-55](../../plan-runs/SAL-PL-55/summary.md) added
  [profile preview](../architecture.md#previewing-a-profile). A trial can change
  the model of one review and show why. The same choice is already possible when
  proposing a task. Preview has no effect on running work or the next task.

Leave preview isolated. If it starts to complicate ordinary model selection or work
on the Desk, consider removing it before extending it. Full comparisons from both
plans remain in the history of this file at commit `76338c4b`.

### The idea worth keeping

A person could bring a practice such as visual review into a repository in one
decision. A plugin would supply related contributions, perhaps a reviewer, a check
and a way to inspect pictures. A profile would choose them. Someone looking at a
review could follow it back to the rule and supplier that put it there and see
what would change if they removed it. [Cordis](https://cordis.run/en) inspired
the idea of composing a working system from named contributions.

If we return to it, keep these constraints.

- Salon enforces independent review, protected paths, gates, limits and budgets
  (SAL-CN-10, SAL-CN-4, SAL-CN-13). A plugin can add a requirement. It cannot
  waive one, grant itself access or increase its allowance.
- A checkout, a preview and a Desk proposal grant nothing. The person sees
  the consequences and decides. A change to a dependency can change those
  consequences even when the profile text is unchanged.
- Every choice has an explanation. Missing requirements and conflicts identify
  their sources. Discovery order decides nothing. Keep one way to choose what runs.
- Approved work keeps its terms. The build in use continues it. Check authority
  at use and stop if a required capability is withdrawn. Keep results readable
  without the supplier.

### When to reconsider profiles

Try visual review with an ordinary workflow, an independent reviewer and
[`look`](../workflows.md). Find out whether the pictures help someone decide
and where the existing tools fall short. This trial can stand on its own.

Reopen profile adoption when a second domain, perhaps Nova's art or game checks, exposes
a shared need that roles, workflows and settings handle poorly. Bring two real
examples, the repeated work or failure, and the existing complexity a shared
contract would remove. Show how the Desk would help the person use it.

Until then defer saving and adopting compositions, plugin management on the page,
bundling visual review and letting the Desk propose profile changes. Distribution,
third-party execution and a registry have no place in the current programme.

### A worked comparison

In SAL-PL-54's first attempt of an unnamed plan task, the author could write
under `src/**`, use checks, fetch from an allowed host and read a cited task log.
With a provider that calls tools directly, the test observed this offer in order:

`delete`, `build`, `test`, `report`, `name_task`, `cannot_do`, `describe_change`,
`plan_step`, `send_report`, `report_friction`, `post`, `read_board`, `withdraw_post`,
`fetch`, `read_log`.

The test could see the provider request. A later reader of the task log cannot
recover that list from calls alone. The same distinction matters when the Desk
explains a decision.
