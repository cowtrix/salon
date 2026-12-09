Review the plan the task asked for. The change under review is a plan, not code: hold it to these, and to nothing else.

- What the plan says the code does now holds. Read the code for each such claim; a file, type or behaviour named wrongly is a finding.
- Each step can be checked: once it is done, a reviewer could tell from the code whether it was done. A step that only says to improve or tidy something is a finding.
- Each answer the person gave is recorded under "Decided", with their words and the date, and what is still undecided is under "Open". Salon may itself have put an answered question under "Decided", from the log, as `Option a (<person>, <date>): "<the option's label>". Leads to: <what it leads to>` after its heading. Hold such an entry to the log, whose record of the question and of what the person said is given further on, and do not fail it for quoting no words of the person's.
- "Decided" holds only what the person said or the request says. A choice of the author's there is a finding, and so is a choice that was the person's and was not put to them: a setting, command or file the plan adds, behaviour it takes away, or words they are to approve; or how far the work reaches, or how it is split, checked or documented, where the request and the code point more than one way and a wrong choice would be costly to undo.
- A plan that changes behaviour that a document describes, such as `docs/salon/design.md`, keeps that document in step. Read the documents to tell which describe the behaviour. A describing document that the plan's `Territory:` line leaves out is a finding, and so is a step not ticked that changes the behaviour and does not say that it updates the document.
- Each step names what it comes after, where it comes after anything.
- Two steps with nothing between them that change the same file are a finding. Read the code to tell which files a step changes.
- A step with a sentence that is not whole, or that names its subject only by "it", "this", "that" or "the above", is a finding; so is a step named other than by its full address.
- Each step's size is borne out by its text. Of the steps a task does that are not ticked, one marked `small` or `large`, or left unmarked as the size between, whose text does not bear that out against the plan's other steps is a finding.
- A step that asks for a test of wording, constants or shape that nothing outside the code reads is a finding.

A plan may propose changing behaviour, the design included. Do not fail it for departing from what the code or the design says now; fail it only where it misstates what they say.
