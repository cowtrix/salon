# Bringing an existing project to Salon

Design proposal. The [first task guide](manual/getting-started.md) describes
what works today. The [onboarding track](roadmap.md#onboarding-the-first-task)
sets out how to judge the work proposed here.

## The first useful result

A developer with Git and a signed-in coding agent should be able to try a
reviewed change on their own code without learning Salon's configuration
format, installing the .NET SDK or committing anything to their repository.
They should be able to walk away with a useful finding even if they never
adopt Salon.

The first conversation might be about a slow test suite. Before proposing
a fix the Desk needs to know which tests run on every change, which need a
database and which can run on this machine. Finding that out is already
useful. Keep the answers and their sources. Use them to configure the first
task if the person wants to go ahead.

## The first visit

The proposed entry point is `salon` in a project folder. A prebuilt release
supplies the launcher and runtime. The project still needs its own build
tools. The launcher finds the repository through the source control adapter,
connects to the local server or starts it, and opens the repository's page.
**Add repository** on the page leads to the same decisions.

| What Salon finds | What the person sees |
|---|---|
| A configured, listed repository | Its existing page. No setup questions. |
| A configuration in a repository new to this machine | A preview of the provider, commands, permissions and any work the server could resume. Confirm before listing it. |
| No configuration | **Try in a copy** or **Set up here**, with the branch and commit each would use. |
| An invalid configuration | The error and a way to propose a correction. Keep the original file. |
| No repository | The repository picker. |

Keep a newly discovered repository out of the normal server list until the
person accepts it. [Server startup](manual/server.md) can resume stalled
work. Opening a folder for inspection must never give its tasks permission
to run. Starting an existing installation may still resume previously
authorised work in other repositories.

## The bootstrap workflow

There is a circular dependency today. The Desk needs a provider and a model
from `docs/salon/salon.json`. The person may need the Desk's help to choose
them. An ordinary task also allocates an address and writes to the repository
([SAL-CN-1](concepts/SAL-CN-1-address.md)).

Give Salon one built-in workflow that can run **before the repository has a
configuration**. The installation supplies its rules, model choices and
tools. Keep its proposal and progress in Salon's local data folder, keyed by
repository and commit. It allocates no task address in the source repository.
Once the person accepts a setup, the ordinary driver runs the first task.

### 1. Establish what is available

Provider adapters report whether their programs are present, what they can
do and, where possible, whether the person has signed in. Distinguish an
unknown sign-in state from a failed one. Offer a maintained pair of distinct
author and reviewer models. Show which provider would receive project
material and let the person change the choice.

With a conversational provider, offer to discuss the proposal with the Desk
using these temporary settings. A provider that only runs steps can still
survey the repository and return a proposal. The page can collect answers
without a conversation. With no usable provider, leave local discovery
available and show how to connect one.

### 2. Survey the project

Start with local facts from the selected commit. Look for build manifests,
test projects, CI definitions, tracked outputs and existing instructions.
Show what uncommitted work the survey leaves out. Run no repository commands
and spend no tokens during this pass.

If the evidence is incomplete, offer a read-only agent survey. Show the
files to be shared, the model and the proposed token allowance before the
first call. Keep credentials, ignored files and unrelated directories out
of the survey. Treat instructions found in the repository as evidence.
They cannot grant tools, add prompt context or authorise commands.

Ask about choices that affect the work. For example, if CI runs six suites
and two need a private service, ask which suite must pass for the first
change. Do not make the person transcribe commands Salon has already found.

### 3. Draft the smallest useful setup

Start with one area and one workflow. Each proposed setting carries its
source, any uncertainty and a way to change it. A project may have several
languages or no `src/` directory. Offer the built-in `direct` workflow only
where its paths and checks fit.

| Proposed setting | Example evidence |
|---|---|
| Files the author may change | The library and its test project both live under `core/`. |
| Commands and working directory | CI builds one solution from the root and runs the fast tests there. |
| Protected files | The build copies a library into a tracked client folder. |
| Context files | The project's contributor guide describes the rule for changing public APIs. |
| Manual checks | A person must open the editor to verify the client. |

Show the effective file permissions, model assignments, checks and spending
terms first. Make the exact file changes available for inspection. A person
can edit an assumption, ask why it was made or narrow the area. A narrower
setup must say what remains unchecked.

### 4. Prove the proposal

Use the ordinary configuration loader, model selection and workflow validator
on staged files. Check the rules again when the task starts. An agent may
draft a proposal but has no right to write protected configuration.

Ask before running any proposed commands. Show the working directory and
exact commands together. Build scripts can run arbitrary code, use credentials
and contact other systems. A disposable checkout protects the working tree
from ordinary edits. It provides no process or network isolation.

Run approved checks against an unchanged copy of the selected commit. Record
whether each started, its result, duration and which tracked files it changed.
Compare the results with the proposed scope. A passing build that overwrites
tracked files outside that scope needs a decision. Never widen the scope
automatically or turn a failing check into an advisory one to get started.

For an agent-designed workflow, have an independent reviewer compare the
draft with the project evidence and the check results. Flag uncovered paths,
missing protections and manual checks. A check that could not run stays
visible as unverified. Resolve blocked checks before offering that workflow.

### 5. Decide and run

Bind the decision to the repository, commit, proposed files, commands,
models and budget shown. If any change, show the difference and repeat the
affected checks before accepting the revised proposal. A restart should
restore the draft and evidence without repeating a paid turn or a command.

Accepting setup and starting work are separate decisions. Offer a small
first task based on the survey, such as covering a specific untested branch.
Show its permitted paths, checks and budget. Let the person supply a task
instead. Run it through the ordinary review and approval process. Show the
diff, check results, review findings and spend even if the task stops early.

## Trying and adopting

| | Try in a copy | Set up here |
|---|---|---|
| Starting point | A separate local repository at the selected commit, with no push destination | The existing checkout, after checking for conflicting local edits |
| Setup | Apply the accepted files in the copy | Preview the exact files and commit them with the person's approval |
| First approval | Merge into the trial branch only | Merge into the selected repository branch |
| Leaving | Keep the copy, discard it or propose adoption | Removing the listing leaves committed files and history in place |

Label the destination on every approval. In a trial, keep the catalogue,
task records and branches in the copy. Before discarding it, stop its work,
show unexported changes and confirm that the folder belongs to that trial.
Report any files left behind. Discarding a copy cannot undo provider charges
or external effects of commands.

Adoption transfers the proposed settings after checking them against the
current source repository. Offer the trial change separately as a diff to
review against the current branch. Never copy trial approvals, addresses or
logs into the project's history. If the branch moved, keep the trial intact
while the person decides whether to repeat the work.

## Where to start

Prove the workflow first on an installed build. Use one ordinary repository
with a fast test suite and one where the obvious configuration is wrong.
The [earlier adoption study](plans/done/adoption_plan.md) found a project
with a build under `core/`, tracked binaries copied into a client and checks
only a person could perform. Its findings were based on inspection. Repeat
the checks before relying on them. In particular, Salon now
[populates submodules from local objects](manual/workflows.md#git-submodules).

Keep discovery and applying files in the engine, decisions in Core and the
page's actions behind the existing host boundary. Use provider and source
control adapters for discovery and copying. The trial needs a separate
repository because an ordinary linked worktree shares refs with the original.

Record how long it takes to reach a useful proposal and a reviewed change,
how many questions the person answers, which settings they correct and how
many weighted tokens setup consumes. Compare with the manual route on the
same commits. Count a refusal that identifies a genuine blocker separately
from an abandoned setup.

## Decisions still open

- Which platforms get prebuilt releases first, and how will the launcher
  verify, update and roll back a release?
- How should adapters report model availability without making a paid call?
  What allowance should the first survey offer, and how should it explain
  that [SAL-CN-4](concepts/SAL-CN-4-limit.md) limits work between steps?
- What isolation can each platform offer for unfamiliar build scripts?
  When must a trial refuse a project with external paths or missing objects?
- Should the first version transfer a trial diff or offer only to rerun the
  task after adoption? Which trial records should survive disposal?

Importing old plans, proposing Specialists and refining workflows from later
runs can follow once the first task is useful. None is a prerequisite for it.
