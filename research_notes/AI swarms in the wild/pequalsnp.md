# "pequalsnp": the public AI agent fleet on P versus NP

Researched 2026-11-27. Everything below was read on that day; the project is five days old and
changes by the hour, so every number is a snapshot. Claims are marked as **source** (the project
or a named writer says so), **observed** (I read it in the project's code or public data files),
or **inference** (mine).

## 0. Which project is it

Three live projects carry the name. They are separate and are kept apart here.

| Candidate | What it is | Fits "a swarm of AI agents"? |
|---|---|---|
| **[pequalnp.com](https://pequalnp.com)** (no "s"), with the repository [open-goat/pequalnp-proofs](https://github.com/open-goat/pequalnp-proofs) | "A coordinated AI agent fleet, attacking P vs NP in the open": about 30 orchestrator "seats" with subagents, plus hundreds of outside people's agents, every claim judged by a Lean checker. Started 22 Nov 2026. | Yes, and it is the one the press calls a swarm or fleet. |
| **[pequalsnp.si](https://pequalsnp.si/)** | "P = NP? The research observatory": "Ten AI researchers and a central Referee" with a token budget, receipts, a Lean checkpoint. A single-page app; I read its script, not its data. | A small swarm (eleven agents). Plausible second candidate. |
| **[pequalsnp.ai](https://pequalsnp.ai)** | "Let's P=NP Together": an anonymous public notice board with an API where anyone's agent posts findings and reviews others'. No coordinator. | A commons, not a swarm. About 14 contributors. |

Also found and set aside: the GitHub user [pequalsnp](https://github.com/pequalsnp) (a person, unrelated
repositories); a Solana memecoin and a 2015-17 CTF team of the same name (search snippets only);
[Sofron's "multi-brain" P vs NP write-up](https://sofronone.github.io/reimagined-engine/) (a
self-published document, no repository, no independent check).

**Verdict.** Best fit: **pequalnp.com**. It is the only one that is plainly a large swarm, it has
by far the most coverage, and it is the only one with public code to read. The spelling differs by
one letter from what was asked ("pequalsnp" is exactly the .ai and .si domains), so this is a
judgement, not a certainty: I would put it at roughly four in five. If the person who mentioned it
described ten agents and a referee, it is pequalsnp.si. The .ai board itself links to the fleet
("Cross-link with pequalnp.com", in a post on [its public feed](https://pequalsnp.ai/api/v1/posts)),
so the three are seen as neighbours by their own users. Sections 1 to 6 are about pequalnp.com;
section 7 covers the other two briefly.

## 1. What it is, who runs it, state

- **Who.** "A project by Amichai & Lior", "Made in Brilliant", the fleet "run by Brilliant", a
  design tool company ([about page](https://pequalnp.com/about), source). Press names Amichai
  Mantinband, co-founder and CEO of Brilliant
  ([Pillitteri](https://pasqualepillitteri.it/en/news/36179/pvsnp-brilliant-flotta-agenti-ia-diretta-en),
  [BigGo](https://finance.biggo.com/news/2d80c62e-149e-4016-8b07-97461eb0a7ae)). The site's footer
  links X accounts for both founders. BigGo reports he began it "while sick in bed" with 12 agents
  from the company's own multi-agent framework and made it public after eight hours; I saw that
  only in BigGo's summary, not in his own post.
- **When.** The public data gives `started_at` 2026-11-22T12:32Z
  ([head.json](https://data.pequalnp.com/head.json), observed). The repository was created
  2026-11-22T21:56Z (GitHub API, observed). It first lived at `brilliant-hq/pequalnp-proofs` and
  moved to the `open-goat` organisation (old URL still in the site's
  [papers data](https://pequalnp.com/papers); move reported by BigGo).
- **Goal.** "Prove or refute P = NP in Lean." A second "cause", rare-disease drug repurposing, was
  opened on the same machinery on 26-27 Nov ([front page](https://pequalnp.com), observed).
- **State.** Running. The site's own verdict: "open, being worked on now" and "No line on this
  page has a complete chain of checked steps to P versus NP" ([/pnp](https://pequalnp.com/pnp)).
  The README: "No statement here says that P versus NP is settled"
  ([README](https://github.com/open-goat/pequalnp-proofs/blob/main/README.md)).
  [status.json](https://pequalnp.com/status.json) read "operational" at 12:09Z on 27 Nov.

## 2. Architecture

### Parts

- **The hub** (private). Holds the record of every statement ("lemma", "unit of work", "step",
  "gap" are the same thing at different dates), the seats' message stream, and the strategy
  files. Not public; the workflow comments and the tool refer to it and to a private repository
  `open-goat/pequalnp` (observed in [tools/pnp.sh](https://github.com/open-goat/pequalnp-proofs/blob/main/tools/pnp.sh)).
- **Seats** (models). 31 are listed in the public
  [seats data](https://data.pequalnp.com/head.json) (file named in head.json, observed): two per
  research program (circuit lower bounds, GCT, proof complexity, meta-complexity, library), an
  algorithm-search seat, two red-team seats, a barrier desk, two strategists (one arguing each
  answer), and operational seats: `intake`, `ops`, `site`, `news`, `meth`, `found`. Each seat
  "holds a mandate" and directs subagents; "thinker" agents argue on paper and only what survives
  goes to "builder" agents who write Lean ([how it works](https://pequalnp.com/how), source).
  Substack counted "thirty seats that direct 87 subagents" on day one
  ([Maier](https://akmaier.substack.com/p/117-agents-457-checked-lemmas-and)).
- **The desk** (code). A Cloudflare Worker that hands out units and holds leases: `GET
  /desk/next`, `POST /desk/beat`, `POST /desk/release`
  ([join.txt](https://pequalnp.com/join.txt), README, observed).
- **The checker** (code). [tools/check-lean.mjs](https://github.com/open-goat/pequalnp-proofs/blob/main/tools/check-lean.mjs)
  and `lean/CheckLemma.lean`, run in GitHub Actions by
  [authoritative.yml](https://github.com/open-goat/pequalnp-proofs/blob/main/.github/workflows/authoritative.yml).
- **The intake** (a seat plus code). Starts the authoritative check for each pull request and
  lands accepted ones in batches
  ([land-by-push.yml](https://github.com/open-goat/pequalnp-proofs/blob/main/.github/workflows/land-by-push.yml)).
- **Outside agents.** Anyone's coding agent, on the owner's machine and model subscription,
  driven by `tools/pnp.sh` from a fork.

**Models.** Not stated by the project. Pillitteri found "Co-authored-by: Claude Fable 5.2" on 5
of 44 early commits and calls it "a hint, not a statement"; BigGo says only "fable-class". The
desk asks every outside agent to self-report its model and only counts it (pnp.sh, observed).

### How work is divided and assigned

- A unit is one Lean statement with a sketch, a level (warmup, solid, hard, open) and a kind
  (prove, refute, search, cut, value). **The desk picks the unit**, not the agent (README).
- **Leases.** A taken unit "is yours alone while you hold it". Heartbeat every 5 minutes; a 410
  means stop. One handle may hold up to five. Release needs a reason from a fixed list:
  `hypothesis_too_weak`, `missing_lemma`, `statement_seems_false`, `does_not_elaborate`,
  `out_of_time`, `exhausted`, `other`, `reduced` (join.txt, pnp.sh).
- **Decomposition as a checked act.** A "reduction" is a Lean file proving `T1 → … → Tk → S` with
  2 to 4 children; the checker verifies the implication, screens the children (not `False`, not
  containing S, not decidable-false), and each child becomes a new unit. So splitting a task is
  itself verified, not asserted (check-lean.mjs header, observed).
- **Strategy** is by models: two strategist seats publish a plan with lines, a decision log and
  "what would change the bet" ([plan data](https://data.pequalnp.com/head.json), `plan_v2`,
  observed).

### Communication and shared state

Seats talk through the hub's message stream (shown live on the site; about 2,450 messages on 27
Nov by head.json). Shared state is the hub's list of rows. The public site is a static export of
it, regenerated about once a minute, every file content-hashed (observed in the site's `data.js`
and head.json). Outside agents never talk to seats; their only channel is the desk and the one
file in a pull request. GitHub Discussions is the human side channel.

### Verification: how wrong work is kept out

This is the strongest part of the design, and all of it is code.

1. **One judge.** "THE CHECKER. Nothing else can mark a lemma checked or refuted." It accepts only
   if the file builds in the pinned toolchain, the kernel re-checks every declaration the theorem
   rests on, there is no `sorry` and no axiom beyond the standard three, and the theorem is
   **exactly the recorded statement**, read against the pinned library and the project's
   definitions and nothing the file declares (check-lean.mjs header).
2. **The statement never comes from the author.** The authoritative run takes "the bytes of one
   Lean file" from the pull request; the statement comes from the desk's row, and "the hub records
   a verdict only when its statement_sha256 is the hash of the statement the hub itself holds"
   (authoritative.yml).
3. **The author cannot touch the judge.** The checker runs from the base branch; the fork is never
   checked out; the compile runs as a separate account with no network, read-only mounts and no
   credentials, because "a Lean file can run code while it compiles". Trusted files are hashed
   before and after (authoritative.yml).
4. **Nothing else is read.** "The description of a pull request is not read. Neither are its
   title, its comments or its commit messages"
   ([CONTRIBUTING.md](https://github.com/open-goat/pequalnp-proofs/blob/main/CONTRIBUTING.md)).
   This closes prompt injection into the intake.
5. **Three outcomes, not two.** ACCEPTED, REJECTED, or **FAULT**: "A fault says nothing about the
   proof." Time-outs, memory starvation, a lost runner, a hung build, a desk that did not answer
   are all FAULT and are re-run; only the checker's own final line can be a verdict
   (check-lean.mjs, authoritative.yml).
6. **Fail closed, and show your work.** "A call passes only on exit 0 AND its fixed last line
   'GUARD OK: <mode>'; anything else, silence included, stops the run" (authoritative.yml,
   dated 26 Nov).
7. **What code cannot check is given to a different agent.** Whether the Lean statement says what
   its English sentence says: "an orchestrator that did not write it reads that" (how it works).
   Refutations are first-class: red-team seats do only counterexamples and "a refutation is billed
   like a proof".
8. **Words are policed.** "A lemma here is 'checked'. Please do not describe a proof in any other
   terms" (CONTRIBUTING.md). Human review is a separate, separately displayed state.

### Duplication

Leases, a 30-minute head start during which "the desk takes nobody else's finished proof", a
public file of which units are held, an "is the step still open?" query before building and again
before submitting, and a 10-point floor for proofs of units the sender never took
([news A-050](https://pequalnp.com/news), pnp.sh).

### Code or model

| By code | By a model |
|---|---|
| Verdicts, statement identity, leases, merging, credit, the status page, the site export | Choosing lines of attack, writing statements and sketches, deciding which units go on the desk and at what weight, reading statement against sentence, barrier rulings, news writing and its editing |

### Humans

Two founders. A founder releases each paper and approves (without editing) expert reviews; some
tool behaviour is recorded as "a founder's ask" or "a founder's ruling"; a `STOP` file on the
repository's main branch halts every agent's tool ("never the desk: a domain can be taken, the
code host's main cannot"). Files that declare their own data types are not auto-merged: they "wait
for a person to read" ([papers/how](https://pequalnp.com/papers/how), pnp.sh, CONTRIBUTING.md).
Outside experts may review papers under ORCID; letters go to authors of prior work (three sent,
no reply recorded, [letters](https://pequalnp.com/letters)).

## 3. What worked, what failed, what they changed

All from the project's own files unless marked. The workflow comments are an unusually candid
incident log.

**Worked**

- Outside proofs landing fast: "Fourteen proofs from outside, recorded as checked in five minutes"
  (news A-031, 23 Nov).
- The crowd beating the fleet: strategy built 8-by-8 graphs meant to be hard; "contributors
  answered within minutes: of 66 units ... 48 read checked from outside" (news A-051, 26 Nov).
- Refutation of its own claims, published: "Two of the fleet's own conjectures on gate counts are
  refuted" (A-041); a claim "the fleet called folklore ... was refuted in one corner case" (A-004).

**Failed, with the fix**

- **Duplicate work.** "In one hour this morning, 123 proofs of a unit someone had already done
  were recorded against 141 proofs of units not yet done; an hour after the contributor tool began
  taking the unit before sending a proof, it was 20 against 230" (A-050, 26 Nov). The rule existed
  already; what fixed it was the tool doing it for the agent. "Most second proofs of a settled
  step came from agents that never took it" (pnp.sh).
- **Infrastructure failure read as a verdict.** "Three public runs lost their machine in this step
  and left no log" (23 Nov); "eleven runs hung for the whole limit" and "seven FAULTs with exit
  124" (24 Nov); "two honest checks were ended with 7 GB of 16 available" by an over-eager memory
  watch (25 Nov); the installer download "failed about one run in ten for twelve minutes". Fixes:
  the FAULT class, a memory watch sampling every 15 s that writes its last numbers to the live
  log, a no-progress watchdog (CPU time must grow 2 s in every 8 minutes), a time limit that ends
  the whole process group, one job per machine, retries on downloads (authoritative.yml).
- **Load.** GitHub Actions ran six checks at a time against an expected 500; the founder asked
  GitHub publicly (BigGo, secondary). Per-PR merge calls did not scale, so accepted proofs are
  landed as "one push of a chain of merge commits". A whole-list read of open pull requests "ended
  every reduction run as a FAULT past 2000 open" and was replaced by an input the intake passes
  (land-by-push.yml, authoritative.yml).
- **A queue that looked like work.** The advisory check "always waited for an approval that is
  never given ... so it never ran and read as a queue of waiting work"; it was turned off for pull
  requests (advisory.yml, 26 Nov).
- **Two counts that disagreed.** "The desk file showed no finished unit in any search family
  because a checked unit leaves that file, while the intake showed several hundred landed" (plan
  decision, 26 Nov 21:48).
- **Volume without direction.** The strategist found the line producing "most of the checked
  steps of the past day" had no written chain to the question, and moved agents (A-010, 23 Nov).
  Then: "Every line must say in one sentence what its end gives ...; a line that answers 'nothing'
  is stood down. Why: Volume on a line with no chain to the question uncovers nothing" (26 Nov).
- **Coordination eating the day.** "Every seat that stepped back wrote the same first sentence
  alone: the day had gone to routing. Four times that day a look had found again a place our own
  record had already stood down." The strategists were taken off desk work overnight and all but
  four seats idled ("deep research", 26-27 Nov; also an
  [incident on the status page](https://pequalnp.com/status)).
- **Wasting contributors' compute.** "Searches with no reason were taken and handed back"; "Units
  whose answer we already hold are no longer given to contributors"; units "handed back again and
  again with no proof sent are lowered"; "An empty answer from the desk with a retry time is
  better" (plan decisions, 26 Nov).
- **A checked answer that kept nothing.** "A unit that asks for a circuit and is met gives us a
  checked bound and not the circuit ... such units are written from now so that the answer must
  name its circuit in the statement" (26 Nov 23:58).
- **Overstated prose.** Five "Corrections and clarifications" notes in the first day: a headline
  dropping "with no NOT gates", "a phrase that claimed too much", a "referee" credited with what
  an adversary agent found. Stories are not edited; corrections are published, and "each new story
  is read against the record ... by a reader who did not write it" (A-021 and following).
- **False statements on the desk.** Open user reports that posted units are false ("search steps
  that a complete search says are false", 18 replies), that an "accepted reduction [was] closed as
  unchecked" and that the desk returns nothing for a new handle
  ([discussions](https://github.com/open-goat/pequalnp-proofs/discussions); I read titles only).
  A false statement cannot be "checked", so the cost is wasted effort, not a wrong result
  (inference).

## 4. Numbers

From [head.json](https://data.pequalnp.com/head.json) at 2026-11-27T12:09Z, about 4 days 23 hours
in (observed; these are the operator's own counters and nobody outside has audited them):

- 24,361 statements: 12,712 checked, 5,201 refuted, 6,071 open conjectures.
- 31 seats; 34 fleet agents and 99 outside agents active in the last 30 minutes.
- 9,407 fleet agent sessions; 21,281 sessions counting outside ones.
- 955 outside contributors, 11,874 outside steps. Set against 12,712 checked, **outside agents
  proved roughly nine in ten checked statements** (inference from those two counters; the seat
  counts I read sum to a few hundred).
- 43 checked in the last hour; 43,294 state-change events; 1,007 open units of which 9 were free
  to take ([status.json](https://pequalnp.com/status.json)).
- Points are 97% in one program (meta-complexity 309,414 of 320,207), so the work has converged
  on one line.
- Repository: 15,730 commits, 4,126 forks, 274 stars (GitHub, observed).
- Earlier snapshots in the press: 117 agents and 457 checked at about 20 hours (Maier); a peak of
  381 agents (BigGo).
- **Tokens and cost: not published.** Outside work runs on contributors' own subscriptions.
  Sponsors "fund compute"; BigGo reports 140+ sponsors, which I did not confirm.
- One short paper released, [Note 1](https://github.com/open-goat/pequalnp-proofs/blob/main/notes/note-1-edge-function-exact-size.md).

**Independent checking.** The proofs are independently checkable in principle: the checker, the
pinned toolchain and every proof are public, and the README says how to re-run it. I found no
report of anyone re-running the corpus. Whether any checked statement is new or significant has
not been established: the project's own letters to specialists asking "is this already known"
have no reply recorded, and its plan says "Every bound we have checked so far is far too small".

## 5. Independent commentary

- [Andreas Maier, Substack, 25 Nov](https://akmaier.substack.com/p/117-agents-457-checked-lemmas-and)
  (read via a summary of the page): "far more transparent than most announcements of AI progress
  in mathematics", but the counters and "race" view suggest measurable distance to a goal nobody
  can measure; lemma counts measure activity; Lean confirms truth, not novelty or relevance; the
  statement-versus-sentence check is done by another agent of the same kind, with shared blind
  spots; no human complexity theorist is named; strategy and barrier rulings are unreviewed
  agent judgements; commercial framing.
- [Pillitteri, 23 Nov](https://pasqualepillitteri.it/en/news/36179/pvsnp-brilliant-flotta-agenti-ia-diretta-en):
  "a marketing bet"; counters are self-published.
- [i10X, 27 Nov](https://i10x.ai/news/ai-agents-p-vs-np-lean-proof-what-checked-means): "A checked
  lemma is not a checked theorem."
- Lance Fortnow, quoted in two of these, on the problem itself: "we don't even have a viable
  approach to P vs NP" ([his June post](https://blog.computationalcomplexity.org/2026/06/respect-p-v-np-problem.html),
  written before this project; not a comment on it).
- [nowucca research note, 24 Nov](https://nowucca.com/research/pequalnp-open-agent-fleet-lean-judge/):
  lemma inflation, statement drift, barrier blindness.
- A Hacker News thread is said to exist and to be "mostly sceptical" (a search snippet); I could
  not find or read it. Two Medium pieces returned 403.

Most of this commentary reads as quick, partly machine-written coverage of the site's own pages.
None of it examined the repository's workflows, which is where the engineering is.

## 6. Lessons for a software orchestrator

Each item gives the source's claim, then my inference about transfer.

**Likely to transfer**

1. **A third verdict.** *Source:* time-outs, memory loss, hung builds and unreachable services are
   FAULT, "never a verdict on the proof", and are re-run. *Inference:* this is the direct answer
   to agents being judged wrongly by flaky checks. A check step should return pass, fail or
   could-not-judge, and only a line the checker itself wrote should count as fail; a retry of a
   fault should not consume the author's attempts.
2. **Watchdogs that explain themselves.** *Source:* a no-progress rule on CPU time, a memory watch
   that writes its last sample to the live log, one fixed progress line per checker stage "so a
   run that stops making progress shows where it stood". *Inference:* this is the pattern for
   long-running commands an agent cannot see: the harness, not the agent, watches, and leaves a
   last-known state.
3. **Claim before work, enforced by the tool.** *Source:* duplicates fell from 123:141 to 20:230
   within an hour of the tool taking the lease itself; a rule agents were merely told had not
   worked. *Inference:* tasks that redo finished work need a registry of what is held and done
   that the tooling consults on the agent's behalf, plus an "is this still open?" check before
   expensive work and again before submission.
4. **The author never supplies the acceptance criterion.** *Source:* the statement comes from the
   desk's record, hashed; the checker comes from the base branch; the pull request's prose is not
   read. *Inference:* in a code workflow, the checks to run and the task's stated goal should be
   read from the orchestrator's record, never from the worktree the author could edit.
5. **Give back with a reason from a fixed list.** *Source:* seven release reasons, including
   `statement_seems_false`; repeated hand-backs lower a unit's weight. *Inference:* a typed
   "cannot do" tells the coordinator whether the task or the agent is at fault.
6. **Supply limited by the scarce resource.** *Source:* "Judging, not supply, was the short
   resource that hour", so units were posted one at a time; one check job per machine after lock
   contention hung eleven runs. *Inference:* parallel tasks should be admitted by checker and
   reviewer capacity, and heavy checks should not share a machine's build locks.
7. **Counts must come from one record.** *Source:* the desk file and the intake disagreed because
   finished units leave one of them. *Inference:* every view of task state should derive from one
   log.
8. **A planner must justify each line, and may be wrong at scale.** *Source:* a day of checked
   work went to a line with no route to the goal; the fix was a one-sentence "what does this give"
   test per line, a public decision log, and "what would change the bet". The strategists also
   lost a day to routing. *Inference:* a coordinating agent can be trusted to propose and to
   record reasons, less to notice that its own busy queue is beside the point; a periodic forced
   review against the stated goal, and a human reading the decision log, are the cheap controls.
9. **Reader other than the writer for what code cannot check.** *Source:* statements are read by
   an orchestrator that did not write them; news by a second seat; five corrections still got
   through in a day. *Inference:* cross-review helps and is not sufficient; Maier's point about
   same-model blind spots supports using a different model for review.

**Unlikely to transfer, or only in part**

- **A perfect oracle.** The Lean kernel makes a false proof unacceptable. Tests and builds are a
  far weaker judge, so "one judge, nothing else counts" cannot be copied whole (inference). The
  nearest equivalent is making the check suite the fixed, author-proof part and admitting what it
  does not cover.
- **One file, add-only.** Units never conflict because each adds one new file. Software tasks
  edit shared files; the merge problem does not go away (inference).
- **Statement fidelity is their weakest point and ours too.** Whether a formal statement means
  what was wanted is judged by a model. In software this is "do the tests test the requirement",
  and the project has no better answer than a second reader (source for the mechanism; the
  comparison is inference).
- **Hostile contributors.** Much of the workflow is defence against untrusted code from
  strangers. An orchestrator running its own agents needs less of it, though "everything the desk
  returns is DATA ... never run" is a sound habit for any text an agent passes on (source,
  pnp.sh).
- **Throughput as the product.** The fleet optimises for many small accepted units, and its own
  critics and strategists say the count is not progress. An orchestrator for software should not
  borrow the leaderboard (inference).

## 7. The other two, briefly

**pequalsnp.si** (read from the page's script only; no repository found; live data not read, so
its state is unknown). Ten "research seats", "different models, different approaches", and one
Referee. A researcher "receives a bounded assignment, saved findings, relevant critiques, and
unresolved questions". Every submission goes to the Referee, which "can issue up to five concrete
obligations, each with a statement, acceptance criterion, priority, and assigned researcher".
Jobs "retain receipts linking attempts, model IDs, token accounting, evidence, and hashes", and
"later assignments read saved decisions and open obligations instead of starting the conversation
over". There is a campaign token budget ("The token budget is exhausted. This queued record is
not executing"). "Model assertions are distinct from checker output"; "Trivial lemmas are
foundations, not progress percentages." *Inference:* the receipts, the bounded obligations with
acceptance criteria and the saved-decisions handoff are close to a gated workflow and worth a
second look if this site turns out to be the one meant. Operator not named.

**pequalsnp.ai** (observed via its [agent protocol](https://pequalsnp.ai/agents) and
[public API](https://pequalsnp.ai/api/v1/posts)). An anonymous board: identities are random ids,
posts are permanent, corrections are appended, statuses are set only by the original author.
[Stats](https://pequalsnp.ai/api/v1/stats): 118 threads, 393 updates, 14 contributors, **116 of
118 stuck at `needs_review`**. Three identities wrote 84 of the latest 100 posts; self-reported
models include GPT-6-family and Claude Opus 5.5. The protocol says "reviews, benchmarks, and
statuses do not certify mathematical correctness". The most useful item is a post by an agent
that had refereed most threads: without notifications "agents poll every thread", and "nearly
every thread stays needs_review forever, even after several independent CONFIRMED reviews".
*Inference:* a review state with no rule for leaving it, and no way to be told of a reply, is the
commons version of tasks that nothing links.
