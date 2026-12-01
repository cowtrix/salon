# Standing texts: what salon tells its agents, in templates of its own

Salon writes what each of its agents is told, in Markdown templates, and stops handing a
step the repository's `CLAUDE.md`.

## Why

The human, 2026-12-01: "`salon` shouldn't really be ingesting claude.md", and then: "we
would prefer to keep this managed within `salon` (similar to how we give the Desk a brief
as to its role) - though we should perhaps consider using some kind of .md template, as
opposed to currently how we have long string embedded in code." On the plan: "Yes, write
the plan, before the arrows task".

## What the code shows

- `SalonConfig.ContextFiles` defaults to `["CLAUDE.md"]`. `Driver.RunOnProviderAsync`
  reads each file at the task branch's head, and `PromptBuilder.Build` puts it whole
  under "Project context" in every step's prompt. Salon's `salon.json` sets nothing, so
  every step on this repository is given some 450 lines written for work done by hand.
- A step has no standing text. Its prompt begins with the one line of its role
  (`StepLibrary`: "Implement the task."), then the context files, the task and sections
  built a sentence at a time in `PromptBuilder`.
- The Desk's standing text is `Desk.Fixed` (`Desk.cs:175`), about 100 lines in one
  interpolated string, with parts built by `Shapes`, `Conditions`, `Assembling` and
  `OfferedRights`. The owner's is `Owner.Standing` (`Owner.cs:247`). What a mend is told
  is `PlanScheduler.MendText`, `FixText`, `ReviseText` and `SentBackText`.
- `ClaudeCommand` starts Claude Code in the step's worktree with `--restricted`, and so a
  step reads no `CLAUDE.md` of its own, the repository's or the user's (step 1). Every
  `CLAUDE.md` a step sees today is the one salon puts in its prompt.

## Shape (the author's, open to the human)

- **Templates are `.md` files in `Salon.Core`**, under `src/Salon.Core/Texts/`, built
  into the assembly as resources: `desk.md`, `owner.md`, `step.md` and the mends'. A value
  is written `{{name}}`.
- **One class fills them**, `Texts.Fill(name, values)`. It refuses a placeholder given no
  value and a value with no placeholder, so a template and its caller cannot drift apart.
  A test fills every template with every caller's names.
- **What depends on the configuration stays in code** and is passed as a value: the
  workflows' shapes, the assembling section, the rights offered, the tool lines. Each may
  become a template of its own later; not in this plan.
- **Reading a resource built into the assembly is not I/O** in the sense of the invariant:
  no file, process, network or clock. The invariant's wording says so.
- **A step has a standing text**, `step.md`, before its role: what salon is, that the step
  works in a worktree of its own on a branch of the task's, that it writes only where it
  is told, that it runs no git, that salon's checks are the ones that count, and that its
  last message is its account of what it did. What `PromptBuilder` now says of the write
  scope, the tools and the verdict stays where it is.
- **`contextFiles` defaults to none.** A repository may still name files, and they are
  given as now. Salon's own `salon.json` names none.
- **Claude Code is started so that it reads no `CLAUDE.md` of the worktree.** Step 1
  found that `--restricted`, which salon already passes, does this. No flag is added; a
  test keeps it.

## Steps

- [x] **1** Find out, with a real Claude Code started as a step is, whether it loads the
      worktree's `CLAUDE.md`, and which flag or setting stops that alone. Recorded here,
      with the command and what it showed.

      Done 2026-12-01 on Claude Code 2.1.333, Haiku, signed in with no API key in the
      environment. A step's flags as `ClaudeCommand.cs:95-102` gives them:
      `claude -p --output-format json --model haiku --restricted --permission-mode
      acceptEdits --permission-prompts none --tools Read,Glob,Grep,Edit,Write --add-dir
      <scratch> --strict-mcp-config --disable-slash-commands --no-session-persistence
      "<question>"`. The question asked, without tools, whether the instructions held a
      heading of the repository's `CLAUDE.md` ("Invariants of the codebase") and one of the
      user's own (`~/.claude/CLAUDE.md`, "Proactive context compaction"). In the temp
      folder it asked instead for a codeword that folder's `CLAUDE.md` gave.

      | Started in | Flags | Repository's | User's |
      |---|---|---|---|
      | salon's checkout | the step's | NO | NO |
      | salon's checkout | the step's less `--restricted` | YES | YES |
      | a new repository in a temp folder | the step's | NO | NO |
      | a new repository in a temp folder | the step's less `--restricted` | NO | YES |

      So a step reads neither, and `--restricted` alone stops both. Its help says it
      "ignores user, project and local settings files" and does not name `CLAUDE.md`;
      that it covers `CLAUDE.md` is what the runs show. The temp folder's own `CLAUDE.md`
      was not read even without the flag, most likely because Claude Code had not been
      told to trust that folder, though no run tested that; it is why the question was
      asked again in salon's checkout. The runs wrote `json` where a step writes
      `stream-json`, which bears on the output only. One run each, the model's own
      answer the measure. The
      Desk's and owner's command (`ClaudeCommand.cs:67-74`) passes `--restricted` too, and
      was not run here. `--bare` also skips `CLAUDE.md`, but signs in only by API key, and
      `--safe-mode` turns off MCP servers, which salon's tools are.
- [x] **2** `Texts`: templates as resources of `Salon.Core`, `Fill` and its refusals.
      Tests.

      Done 2026-12-01: `Texts.cs` (`TextLibrary`, `Texts`, `TextException`), tested over
      templates built into the test assembly. A file's last line break is not part of its
      text, so a template matches a string in code exactly. Salon's own library is empty
      until step 3, and the test over each of its templates passes on none till then.
- [ ] **3** The Desk's standing text, the owner's and the mends' are templates. What each
      gives is the same, character for character, as before: a test compares them with
      the text as it was, kept in the test for this step and removed in the next commit.

      Taken into `SAL-PL-3`, as `SAL-PL-3b`.
- [ ] **4** A step's standing text, `step.md`, put first in every step's prompt. Tests of
      `PromptBuilder`.

      Taken into `SAL-PL-3`, as `SAL-PL-3c`.
- [ ] **5** `contextFiles` defaults to none. Tests, and a first-tier test that both of
      `ClaudeCommand`'s commands pass `--restricted`, saying why.

      Taken into `SAL-PL-3`, as `SAL-PL-3d`.
- [ ] **6** `CLAUDE.md` and `design.md` say where salon's texts are and that a
      repository's files reach a step only by `contextFiles`. The invariant on I/O says
      what a resource is.

      Taken into `SAL-PL-3`, as `SAL-PL-3h`.
- [ ] **7** (human) Run the process tier and install; the arrows task is then given to
      the Desk on the new build.

      Taken into `SAL-PL-3`, as `SAL-PL-3j`.

## Known and left

- A repository that relied on `CLAUDE.md` reaching its steps loses that until it names
  the file in `contextFiles`. On this machine only salon's own repository is listed.
- The roles in `StepLibrary` stay one line each in code.
- The Desk is started in the repository's folder, not a worktree, with `--restricted`;
  by step 1 it reads no `CLAUDE.md` of itself, though its command was not run.
- The user's own `~/.claude/CLAUDE.md` does not reach salon's agents either. Whatever of
  it they should follow is for salon's texts to say.
