# Observed fixes: what the recorded frictions proposed and salon has not built

Salon builds what is left of the fixes proposed for the frictions it has recorded.

## Why

The incidents that `docs/salon/design.md` held are now in summaries, under
`docs/salon/tasks/<date>-1200-design-frictions/summary.md`. The person, 2026-12-18, on
frictions: "The fix is tracked by a plan step or a task." Each proposal in them was checked
against the code on 2026-12-18. What is built is left out. Each step below asks for the rest,
and says what exists.

## Steps

Each step stands alone: read it and the summary it cites.

- [ ] **A1** **Command-line stop asks first.** `salon decline` and `salon plan decline` end
      running work on one command (`Program.cs`, `Driver.GiveUpAsync`). Where something is
      running, each names what it will stop and how long it has run, and waits for a second
      action. An agent or script gives that action as a flag. The page's Decline asks already,
      and who stopped a task is recorded (`GivenUp.By`). Source:
      `docs/salon/tasks/20261125-1200-design-frictions/summary.md`, "Running work was stopped
      by a slip".
- [ ] **A2** **A stopped step is taken up again.** A step stopped while it ran cannot continue
      its provider's session, and nothing says whether a later run did. Where a provider allows
      it, a stopped step is taken up in the same session. The task's summary says of each
      stopped step whether it was taken up again, or begun anew. Today a step runs with
      `--no-session-persistence` (`ClaudeCommand`), and a declined task does not go on. Source:
      `docs/salon/tasks/20261125-1200-design-frictions/summary.md`, "Running work was stopped
      by a slip".
- [ ] **A3** **A finished plan finishes itself.** When the last step of a plan with an address
      is ticked or dropped, after it has landed, salon moves its document to `plans/done/` and
      commits the move, by `PlanFinishing.Finish`. Only `salon plan finish` calls it today. The
      command stays for plans with no address and for a finish that could not be made at once.
      `docs/salon/concepts/SAL-CN-7-plan.md` says so. Source:
      `docs/salon/tasks/20261215-1200-design-frictions/summary.md`.
- [ ] **A4** **A territory change holds its step.** A proposed change to a plan's territory
      names the step it is for, and that step does not start while the change waits. Where the
      step has started or merged, the change offers what will use the new path, such as a new
      step, so one decision settles it. A pending change that no longer applies says so where it
      is decided. The owner's text says a waiting change is told once, not with each message.
      Today `PlanChanges` and the owner's `propose_change` do none of this. Source:
      `docs/salon/tasks/20261217-1200-design-frictions/summary.md`, "A change to the territory
      came after the step it was for".
- [ ] **A5** **Briefs omit what salon enforces.** `Texts/desk.md` already says not to repeat
      the places a step may write or its time limits. The Desk's and the owner's texts say the
      same of everything salon enforces, such as that no agent can activate a Specialist and
      that a definition failing a check is refused with the reason. Source:
      `docs/salon/tasks/20261217-1200-design-frictions/summary.md`, "A Specialist was defined
      by its first job".
- [ ] **A6** **An old build says so.** Where a task runs on an older build than the one
      installed, the page and `salon` say so where it is decided. Where the newer build may hold
      a fix the task waits on, they offer to start the task again on it. Today `decide` and
      `resume` hand over to the task's build without saying so (`docs/salon/manual/installing.md`).
      Source: `docs/salon/tasks/20261217-1200-design-frictions/summary.md`, "A fixed build did
      not reach the task it was fixed for".
- [ ] **A7** **Renames and deletions are checked.** An author's account that says a file was
      renamed or deleted is checked against the paths salon records for the attempt, and the
      reviewer is shown where they differ. A rename that changes only the case of a name takes
      effect on Windows, where git now keeps the old path. Source:
      `docs/salon/tasks/20261217-1200-design-frictions/summary.md`, "A fixed build did not reach
      the task it was fixed for".
- [ ] **A8** **The latest note is marked.** A step's prompt shows the retry and send-back notes
      with their dates, and tells an author to keep an earlier one unless a later one withdraws
      it (`PromptBuilder.RetryNotes`). Both author and reviewer are also told that a later note
      replaces what it contradicts, and which note is latest. Source:
      `docs/salon/tasks/20261217-1200-design-frictions/summary.md`, "A fixed build did not reach
      the task it was fixed for".
- [ ] **A9** **Searches name what they left out.** `list_files` and `search_files` skip a
      binary file over the size limit as they skip any binary, with no warning. They say what
      was left out only where it falls under the prefix asked, and name it: the files over the
      limit, and the first folder that the total limit cut short. Today `StepFiles` says only
      that some files were too large or could not be read. The manual says what the tools say.
      Source: `docs/salon/tasks/20261218-1200-design-frictions/summary.md`, "A search warned of
      files it would never have shown".
- [ ] **A10** **A cited question gives its words.** The standing texts of the Specialist, the
      Desk and the owner say that a brief that cites a question gives its words, not only its
      address. A committed document cites no question that is not answered. Source:
      `docs/salon/tasks/20261218-1200-design-frictions/summary.md`, "A task was given an address
      it could not look up".
- [ ] **A11** **An answer settles other questions.** When an answer arrives, the Desk, a plan
      owner and a Specialist check their other open questions, withdraw those the answer
      settles, and say which, citing the answer. A Specialist has `withdraw`
      (`SpecialistAgent.Withdraw`). The Desk and an owner have no way to withdraw, and
      `Desk.cs` says so; they are given one. Their texts say to do this. Source:
      `docs/salon/tasks/20261218-1200-design-frictions/summary.md`, "One answer settled two
      questions, and one stayed open".
- [ ] **A12** **Docs set all three role models.** `roleModels` accepts `specialist`
      (`SalonJson`), and an unset role takes the default provider's heaviest model, which the
      page names (`ModelSelection.ConversationModel`, `WorldColumn.razor`). What is left:
      `docs/salon/manual/model-roles.json` and `manual/workflows.md` set only `desk` and `owner`.
      They set all three, `specialist` too, on a strong model. Source:
      `docs/salon/tasks/20261218-1200-design-frictions/summary.md`, "A Specialist ran on the
      cheapest model by default".
- [ ] **A13** **A changed definition is news.** A change to a Specialist's definition is an
      event it hears, as activation is, with what changed, and its next turn weighs whether its
      plans and holds still stand. Today `SpecialistEvents` has no such event: the standing text
      is rebuilt each turn and nothing says it changed. The events are listed in `desk.md` and
      `docs/salon/manual/server.md`, which say the new one. Source:
      `docs/salon/tasks/20261218-1200-design-frictions/summary.md`, "A Specialist held for a
      brief that had already landed".
- [ ] **A14** **A Specialist's hold is recorded.** `Texts/specialist.md` says that a
      Specialist that waits on something names it as an open question, a proposal or a wait on a
      task, and does not hold in prose alone. Where it has no way to record a wait on a task,
      it is given one. The plane shows it waiting, and the hold ends when the thing arrives.
      Open questions and proposals already mark its node (`WaitRule.OpenItems`, `DeskFeed`).
      Source: `docs/salon/tasks/20261218-1200-design-frictions/summary.md`, "A Specialist held
      for a brief that had already landed".
- [ ] **A15** **A landing or refusal is reviewed.** `Texts/specialist.md` says that after a
      landing or a refusal the Specialist compares what landed with its goal before it
      dispatches more. It proposes no new work while it asks why the last was refused. Where
      decisions depend on one another, it brings the person one at a time. The text stays
      general to every Specialist. Source:
      `docs/salon/tasks/20261218-1200-design-frictions/summary.md`, "A Specialist held for a
      brief that had already landed".
- [ ] **A16** **The record and the text agree.** `Texts/specialist.md` says to keep next
      steps and evidence in plans, and asks a Specialist with no plan to propose one. Where its
      definition names its record, the text says to keep them there, and the definition does not
      also lead it to ask for a plan for the record. Work spanning several tasks still starts
      with a plan. Source: `docs/salon/tasks/20261217-1200-design-frictions/summary.md`,
      "Migration's first turn dispatched before it surveyed".
