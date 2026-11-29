---
task: 20261130-0020-docs
address: SAL-TK-85
workflow: docs
stopped: gate
started: 2026-11-29T13:20:02Z
ended: 2026-11-29T13:21:53Z
branch: sal/tk-85
base: 462e8ff8c11a3836c6a7282ce0fc96de7dd73c26
tokens: 110573
budget: 0
---

# Task 20261130-0020-docs

## Task

> Do step R11 of docs/salon/plans/rights_plan.md. Read the plan, then design.md section 5 ("Tools salon gives agents", which speaks of a shell right) and section 10 ("Spawn rights"), then the built code the passage will describe: src/Salon.Core/Rights.cs, Step.Rights in Workflow.cs, the `rights` section in SalonConfig.cs and SalonJson.cs, Assembly.Hold and Preflight.Check, src/Salon.Engine/StepTools.cs (fetch), WebFetcher.cs, the grant event in Events.cs, ProposalView.razor.
>
> Wanted, with hard limits:
> - design.md: one passage of at most 20 lines, wrapped like its neighbours, in section 5. It says what a right is, that it is defined in code, offered by the `rights` section of salon.json, granted per step and approved with the proposal, recorded as an event and named in the summary, and that `web-read` (the `fetch` tool, with its safety rules, no query string, hosts a list or `any` offered only if salon.json allows) is the first. Say `search` is planned and not built. Add one line each in sections 5 and 10 pointing at the other. No large 'Settled' blocks.
> - rights_plan.md: tick R7 and R11, change Status to say what is built (R1 to R7, with R8 blocked, R9, R10, R12 human), and add nothing else beyond a few lines.
> Read each code line you cite yourself; a wrong claim about the code fails review. Say only what you read. Do not touch other files.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-5 | passed: I added the rights passage to `design.md` and updated `rights_plan.md`. I changed no code and nothing else, and I couldn't build or run anything. Each claim in the passage comes from code I read.  **`design.md`** - **Section 5:** a 14-line passage, "Rights, built 2026-11-30", goes after the shell-right paragraph. It covers:   - **Definition and grant:** what a right is, that it is defined in code, offered by `rights` in `salon.json`, and granted per step to authors only. Approving the proposal is the grant, and a grant may narrow what is offered but never widen it.   - **Preview, event and summary:** the preview marks the rights and warns when a step can read the whole web. `RightsGranted` is recorded when the step starts, and the summary has a "Rights granted" section.   - **`web-read` and `fetch`:** the rules are the ones in `WebFetcher.cs`, and every fetch is logged as a tool call. A step without the right is refused. `search` is stated as planned and not built.   - **Pointer to section 10:** it ends with a sentence saying spawning is to be a right too. - **Section 10:** one added sentence, pointing back to section 5.  **`rights_plan.md`** - **Status:** now reads as built R1 to R7, with R8 not built and blocked on a provider, R9, R10 and R12 the human's, and R11 done. - **Boxes:** I ticked R7 and R11 only.  R2 to R6 are still unticked in the plan, although Status now says they are built. The code for each is in the tree, but I did not check them against the plan's "Done when" tests. Whoever verifies them should tick them. | 65786 | c977d0b4 |
| review | 1 | claude-opus-5-5 | passed: - design.md section 5 (lines 658-670): the new passage is 13 lines, wrapped like the text around it, and covers everything the task asked for: what a right is, defined in code, offered by `rights` in salon.json, granted per step, approved with the proposal, recorded as an event, named in the summary, `web-read`/`fetch` as the first right, and `search` planned and not built. There is no large Settled block. - Every claim about the code was checked against the source and holds. Rights are in `Rights.cs`, with `WebRead`, `Search` and `Offerable`. Only an author may be granted a right: `Assembly.cs:70` keeps rights only on authors, `Assembly.cs:124-127` refuses them on other steps, and `Rights.WebReadGrant` gives the grant to authors only. A grant never widens what is offered: `Rights.Refusals` is called from `Assembly.Hold` (`Assembly.cs:129`) and from Preflight (`SalonConfig.cs:239`). In `ProposalView.razor`, lines 57-59 and 92-99 tag each right on each step, and lines 106-108 show the whole-web banner. `Driver.cs:739-743` records `RightsGranted` after `StepStarted`. `SummaryWriter.cs:58` writes the 'Rights granted' section. - The fetch claims also hold. `WebFetcher` refuses a query string (lines 208 and 222), refuses `any` unless allowed (lines 144-146), refuses local, private, link-local and metadata addresses by host name and by resolved address (`CheckHost`, `IsPublic`), checks every redirect hop again (`RunAsync`), caps size and time, and wraps the text as untrusted (`Wrap`). The count cap and 'one URL' are enforced in `StepTools.FetchAsync` (lines 314-323). That method also refuses a step without the right (line 311) and logs each fetch as a tool call with `ToolCallStarted`/`ToolCallFinished`. - The two sections point at each other. Section 10 gains 'Section 5 says what is built of rights', and the section 5 passage ends with 'Spawning (section 10) is to be a right too.' - rights_plan.md: R7 and R11 are ticked, and Status now names R1 to R7 as built, R8 as blocked on a provider, and R9, R10 and R12 as the human's. Nothing else was changed. R2 to R6 stay unticked while Status calls them built; the task asked for exactly this wording, so it is not a defect of this change. No other files were touched. | 44787 |  |

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/plans/rights_plan.md`
