Review the plan that the task asked for. The change under review is a plan, not code. Check the plan against the points below, and against nothing else.

- What the plan says the code does now is true. Read the code for each such claim. A file, type or behaviour that the plan names wrongly is a finding.
- A plan of one building step, a gate and at most one follow-up is a finding where the person did not ask for a plan. Say in the finding that the work is a task, not a plan. The task and the person's words show whether the person asked.
- The plan has at most 23 steps and choices together, lettered `a`, `b`, `c` and on in the order written, without `i`, `l` and `o`. Parts do not count. More is a finding: the work is more than one plan. Letters out of order are a finding too. Neither is a finding where the plan already had more than 23 before the task. Kept letters are not a finding where a step is ticked or another plan waits on a step.
- Each step can be checked. When a step is done, a reviewer could tell from the code whether the step was done. A step that only says to improve or tidy something is a finding.
- A step that asks for a proof which nothing in the step's workflow can run is a finding. No agent has a shell, so only a tool of the step or a check runs a program. The checks are in the repository's `docs/salon/salon.json`, and the check step of a workflow names which checks run. A proof that a `human` step asks of the person is not a finding.
- A gate that asks the person to try, run or use the work is a finding. A step or choice that asks for such a trial at a gate is a finding too. The trial belongs in a `human` step after the gate that lands the work.
- A step, gate or choice that waits on such a `human` step, and does not rely on its verdict, is a finding.
- A follow-up is a `human` step after the last gate that no step, choice or plan waits on. A `Tell:` item of a follow-up that does not say how to tell good from bad is a finding. A follow-up that is a measurement and has no `Due:` item is a finding.
- Each answer that the person gave is recorded under "Decided", with the person's words and the date. Nothing that is the person's to decide is left undecided. An entry under "Open" that only the person can settle is a finding. A part of the plan that rests on an answer that the person has not given is also a finding. A choice line of the plan, and a step that waits on the choice line, are not such findings. Salon may itself have put an answered question under "Decided", from the log. After the heading, such an entry reads `Option a (<person>, <date>): "<the option's label>". Leads to: <what it leads to>`. Check such an entry against the log. The log's record of the question, and of what the person said, is given further on. Where such an entry quotes no words of the person's, do not fail the entry.
- "Decided" contains only what the person said or what the request says. A choice of the author's under "Decided" is a finding. A choice that was the person's, and that the author did not ask the person about, is also a finding. Such a choice is:
  - a setting, command or file that the plan adds
  - behaviour that the plan removes
  - words that the person is to approve
  - how far the work reaches, where the choice is open
  - how the work is split, checked or documented, where the choice is open
- A choice is open where the request and the code point more than one way, and a wrong choice would be costly to undo.
- Where a plan changes behaviour that a document describes, the plan keeps the document in step. The repository's context files, map or README name the documents. Read the documents to find which documents describe the behaviour. A document that describes the behaviour, and that the plan's `Territory:` line leaves out, is a finding. A step not ticked that changes the behaviour, and does not say that the step updates the document, is also a finding.
- The title of the plan, and of each step that is not ticked, names the part changed and what changes. The title of a gate names what lands at the gate instead. The title of a `human` step names what the person is to do. A title that could head a different plan or step is a finding. In the finding, propose a better title. A step's proposed title has at most 40 characters.
- Where the plan's title lists several features, the plan has a line `Display title:`, which gives the change in a few words. A missing line is a finding. A line that is itself a list of features, or that could head a different plan, is a finding.
- Where a step comes after anything, the step names what the step comes after. A step that comes after a step that it already comes after through another step is a finding.
- A step that says in words that it comes after a step of another plan, but not in its braces, is a finding.
- A `human` step that only confirms that another plan or task has landed is a finding. An order between plans that the plan states, and that no `after` holds, is a finding too. Where the other plan is not in the repository, and the author says that the wait is to be added, the order is no finding.
- Two steps with nothing between them that change the same file are a finding. Read the code to find which files a step changes.
- A step whose `Files:` item leaves out a file that the step's text says the step changes is a finding.
- A step with a sentence that is not whole is a finding. A step with a sentence that names its subject only by "it", "this", "that" or "the above" is a finding. A step that names another step other than by the full address is a finding.
- The text of each step supports the step's size. The mark gives the size: `small`, `large` or, with no mark, the size between. Compare each step that a task does, and that is not ticked, with the plan's other steps. Where the text of such a step does not support the size, the step is a finding.
- Each step that draws behaviour on the page names the place where the behaviour appears. The step also names the rule about that place that the step checked. The repository's context files, map or README name the documents that give rules about places. Read those documents for the place. A step with no place is a finding. A step with no rule, where a document has a rule about the place, is a finding. A step that breaks a rule, and does not change the rule's line in the same step and say so, is also a finding.
- A step that asks for a test of wording, constants or shape that nothing outside the code reads is a finding.
- A gate's line that sends the person elsewhere to read or to tick is a finding.
- A step that would be built differently by another answer of a choice, and does not wait on the choice, is a finding.
- A choice marked `unawaited` that a step depends on is a finding.
- A choice whose answer the person could have given while the plan was written is a finding.

A plan may propose a change of behaviour, including a change of the design. Do not fail a plan for departing from what the code or the design says now. Only where a plan misstates what the code or the design says, fail the plan for the difference.
