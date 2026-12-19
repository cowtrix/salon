# Preview how a profile changes a review

Display title: Preview profiles

Territory: src/Salon.Core/**, src/Salon.Engine/**, src/Salon.Cli/**, tests/Salon.Core.Tests/**, tests/Salon.Engine.Tests/**, docs/salon/manual/commands.md, docs/salon/manual/architecture.md, docs/salon/plugin-design.md

## Goal

Second plan of [Composing salon with plugins](../plugin-design.md), after SAL-PL-54.
A person can ask what would change if a different model judged a step. Show the
ordinary workflow beside the proposed one, why each model was chosen and whether
the result still passes salon's workflow rules. A repository needs no edits to
preview the shipped profile.

Try one contribution end to end. A plugin supplies a model choice for a named
review in the workflow being previewed. A profile chooses the plugins. The
workflow still supplies the role, order, gates, loops, checks and rights. This
gives us one meaningful choice between suppliers before we design ordered additions.

No profile takes effect. No change to task start, proposals, approval, continuation,
records or the page. Do not install packages, load plugin code, discover files on
checkout, run checks, contact providers or start work. Keeping approved work usable
across changes and adopting a profile belong to the next two plans.

## The person's trial

Run `salon profile preview direct` in a configured repository. It compares ordinary
selection with the shipped `default` profile. Show the steps in workflow order,
including the effective provider and model of each agent, how the reviewer was
chosen and whether the two sides agree. A matching default is a useful result.

Then run `salon profile preview direct --file trial.json --profile second`.
Here `other` stands for an existing configured model name. The example assumes
it differs from both the usual reviewer and the author.

```json
{
  "version": 1,
  "plugins": [
    { "id": "alternative", "revision": "1", "requires": [],
      "review": { "step": "review", "model": "other" } }
  ],
  "profiles": [
    { "id": "second", "parent": "default", "enable": ["alternative"] }
  ]
}
```

The result names the changed step, the author it judges, the old and new model
and provider, their configured weights and the chain from profile to supplier.
Weights describe relative charges. Token use is unknown. Show unchanged checks,
rights, write scopes and gates compactly. No extra turn or access is requested.
If the choice makes an author its own judge, fail with the steps, supplier and
reason. Neither outcome changes the next ordinary task.

## What a trial means

- Take one workflow by built-in name or explicit file path, as for `salon task`.
  An assembled workflow is supplied as a complete workflow file, including its
  assembly flag. Start both sides with the same parsed definition and repository
  configuration read once. Preview a standalone task. Plan territory, delegation,
  live provider availability and attempt-specific tool offers are outside this answer.
- Without options use the built-in root `default`, which keeps ordinary choices.
  Require `--file` and `--profile` together for a trial. Read only that explicit
  local JSON document for additions. No imports, commands or paths in contributions.
  Use version 1 as the contract for the whole document. Refuse unsupported versions,
  unknown fields, repeated keys, malformed entries, duplicate identities within
  either list and any attempt to redefine the default profile. Use exact, case-sensitive
  identifiers. Never echo raw input or configuration secrets in diagnostics.
- Each profile has one parent and adds the plugins it enables. Follow the chosen
  lineage back to `default`. Include transitive requirements once by plugin id.
  Diagnose missing references and cycles in the reachable graph with the full
  chain. Validate document shape and uniqueness even for unused entries. Unselected
  profiles and unreachable plugins contribute nothing.
- Each plugin supplies exactly one review choice. Its step must exist and be a
  verify step. One supplier replaces the ordinary model choice for that step in
  the candidate only, including an explicit step model. Two distinct suppliers
  for one step conflict even if their values agree. Name both and their chains.
  To resolve the conflict, select a profile that enables only one. A child cannot
  silently displace its parent. Other steps retain their original choices.
- Preserve the source, revision and a digest of each selected declaration including
  its requirements. Use a stable ordering for sets and object fields. Changing a
  reachable dependency's contents under the same revision changes the trace even
  if the profile is untouched. When provider, model id and weight agree, report
  a supplier or alias change as a change of source only. Keep the comparison in memory.

## Version 1

The shipped root is the in-memory declaration
`{"id":"default","parent":null,"enable":[]}` from `builtin:default`, revision
`1`. It supplies no overrides. Resolve it through the same graph as any parent.
Its digest identifies this declaration alone. Report the workflow source and
ordinary model choices separately, since repository settings can change them.

The example gives every allowed field at each level. All are required. The root
is one JSON object with integer version 1 and two arrays of objects. Either
array can be empty. Each plugin has a single review object. Each trial profile
has a non-null parent id. Both `enable` and `requires` are arrays of distinct
plugin ids, possibly empty. All remaining leaf values are strings. Plugin and
profile ids and references match `[A-Za-z][A-Za-z0-9_-]*` in full. Step and
model names and revisions must contain a non-whitespace character. Use them
verbatim, including provider-qualified names. Trial profiles use the document
version as their revision. Only the shipped root can have a null parent.

Resolve file arguments from the working directory. Check option pairs first,
then read inputs. Report missing or unreadable files by path and configuration
errors by setting where known. Check JSON syntax and duplicate decoded keys at
every depth before version, shape and identity checks, then resolve references,
then validate the workflow. Identify bad fields by document and JSON path.
Malformed data may fail at the first fault in input order. For valid declarations
use ordinal order by id for traversal and diagnostics. An inherited or shared
plugin contributes once. Keep every incoming edge so every selection chain can
be followed without copying whole paths. Identify trial sources by file, kind
and id, independent of array position.

For each declaration write compact UTF-8 JSON with `Utf8JsonWriter` using its
default escaping, no byte order mark or trailing newline. Sort keys recursively
and both reference arrays by ordinal string order. Report SHA-256 in lower-case
hex over those bytes. Include every selected declaration's own digest in the
trace. A parent's digest need not change when a dependency changes.

## Where to compare

Read SAL-PL-54's findings in the design before implementing. Reuse its account of
current choices where it fits. Preview has supplied inputs and no task log. No
historical claim or invented attempt is needed.

`Templates.Resolve` in `Salon.Engine/Setup.cs` distinguishes names from paths.
`Driver.StartAsync` binds with `ModelSelection.Bind` and calls
`ConfigLoader.RequireAtStart`. Compare through that validation boundary, including
`Assembly.Hold`, protected paths, checks and independent review. Do not call the
driver to preview. The ordinary side must bypass the profile resolver. Keep the
existing precedence of step choices, role defaults and workflow models. Compare
effective choices even when binding leaves a configured name without an assignment.
Never trust model ids or weights supplied by a document. An assembly can already
carry assignments from `Assembly.Build`. Validate the ordinary input with all
assignments intact. A stale assignment fails the trial. Only after that succeeds,
clear the assignment on each deliberately overridden review in the candidate
copy before rebinding. Preserve all other assignments and step choices.

## Steps

- [x] [[a]] {after SAL-PL-54g; by SAL-TK-621} **Describe ordinary selection.** Read the landed
  explanation and trace a built-in, a repository workflow and a Desk assembly.
  Form a comparison in Core from ordinary workflow values, model choices, origins
  and validation results. In Engine obtain the ordinary side through today's
  binding and start checks. Compare successful choices with requests captured
  from the real driver and refusals with its setup failures. Cover a role default,
  an explicit step choice and an unmapped model. Keep this path independent of
  trial resolution.
- [x] [[b]] {after a; by SAL-TK-622} **Read a trial as data.** Implement the document above.
  Keep file reads in Engine and values in Core. Retain source locations and
  digests. Exercise the example, ambiguous and malformed documents, an unsupported
  version and an attempted executable contribution. Fail before resolving any
  part of a bad document. Cover nested duplicate keys and repeated references.
  Reading the shipped default needs no trial file.
- [x] [[c]] {after b; by SAL-TK-623} **Resolve the selected profile.** In Core follow inheritance
  and requirements, keeping the paths by which a supplier was selected. Exercise
  a shared requirement, a missing parent, missing requirement, both kinds of cycle
  and a conflict inherited through a parent. Reverse declaration and requirement
  order. The same choices, explanations and refusals must result. Change only a
  dependency and show where the trace changes.
- [x] [[d]] {after c; by SAL-TK-624} **Compare the two workflows.** Apply the selected choices
  to a separate workflow copy through its step model choices. Bind and validate
  afresh. Compare the complete effective workflow and origins. Prove default
  agreement for all three paths from a, including a file sharing a built-in id.
  Exercise a changed reviewer, a different supplier of the same model, a missing
  or non-review step and a reviewer sharing the author's model. Refuse an invalid
  assembly even if the proposed model is valid. Test an assembled review with a
  valid prior assignment and one with a stale assignment. The original must remain usable
  unchanged after a successful or refused comparison.
- [x] [[e]] {after d; by SAL-TK-625} **Offer preview on the command line.** Implement the trial,
  help and examples in `docs/salon/manual/commands.md`. Return success for a
  valid comparison including an intentional difference. Fail for bad input,
  either invalid side or default disagreement. Label the failing side and show
  the sources involved. Never present an invalid baseline as a safe change.
  In first-tier command tests exercise both example invocations, a conflict
  and a refusal. Check that a subsequent ordinary selection is unchanged, no
  task or approval appears and no provider or check runs during preview.
- [x] [[f]] {after e; by SAL-TK-626} **Record the limits of preview.** Update
  `docs/salon/manual/architecture.md` with the comparison boundary and the
  design with the actual default comparison, any gaps and the inputs a later
  plan would need to retain. Separate facts about definitions from the authority
  to use them. Give a worked example where the dependency changes but the
  profile does not.
- [ ] [[g]] {after f; gate} **Judge the trial.** The person checks default agreement,
  a changed review and a conflict naming both suppliers, then decides whether to
  land the preview. This gate adopts no profile.

## Verification

Use the first tier with the in-process CLI, simulated source control and a capturing
provider for the driver comparison only. Build the assembly through the ordinary
assembly path. An expected result obtained by resolving the trial twice cannot
demonstrate agreement. Run the trial in a temporary repository so no example needs
a change to this repository's protected files.

## Stretch

Leave multiple competing implementations of a whole workflow, ordered additions,
repository overrides and a persistent comparison format for later consumers.
