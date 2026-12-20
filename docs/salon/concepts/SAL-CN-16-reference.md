# SAL-CN-16 Reference

Kind `CN`: a project term with an agreed meaning.

Not built yet: SAL-PL-57a builds the form and its reading.

## Definition

A **reference** names one record as it stood, in the log of one task or one plan. An
[address](SAL-CN-1-address.md) names a thing, which goes on changing. A reference starts from the
thing and names one line of what salon recorded of it. That line is never written again.

## What it names

| field | what it is |
|---|---|
| `repository` | the repository's key in the machine's list |
| `checkout` | which checkout held the key: a freed key may name another |
| `holder` | the plan's address, or the task's dated id, which every task has |
| `log` | the log's identity: a hash of its first line, the same while the log only grows |
| `record` | the record's number in the log |
| `position` | a place within the record, from nought, where the record holds a list; else left out |

A start of an attempt is named by the record of the start, so two starts under one attempt number
are told apart. A restart of salon changes none of the fields.

## How it is written

As the fields above, in the record or message that holds it. In a task's or plan's log,
`repository` and `checkout` are left out: they are those of the checkout that holds the log, and
are filled in as it is read. Both are the machine's, and would go stale in the repository's own
records. Anywhere else, as in a Desk's conversation or on the page, both are written.

In text for a person or an agent, a record is cited as `<holder>#<record>`, with `.<position>`
where there is one: `SAL-PL-56#88.2`. A task with an address is cited by it: `SAL-TK-632#41`. A
citation carries no log identity, so salon never resolves one or makes a link of one.

## How it resolves

The reference is checked in this order, and the first failure is what is reported.

| report | when |
|---|---|
| unknown repository | the machine's list has no such key |
| another checkout | the key names another checkout. Nothing of that checkout is read |
| unreadable | the list or the log cannot be read, or holds a line that cannot be read. Nothing is said of whether the record is there |
| replaced | another log stands where the named one stood. No record of it is offered, whatever its number |
| missing | there is no log, no record of the number, no such position, or the record is not of the kind the link names |

A reference that resolves says what was recorded. Whether that still stands, such as whether a
landing still quotes a passage, is a question of its own.

The identity is of the first line only. A log cut back to an earlier state and written on again
keeps it, and a record of another kind at the number is then all that shows the change.

A task's or plan's log is not copied to a clone with certainty, and a reference gives no copy of
its record.

## Quotation references

A quotation reference (`QuoteReference`) is a reference to a `GateQuoted` record of a plan, with
the quoted gate and commit beside it: `plan` is the holder, `seq` the record and `position` the
position. The record must name that gate and commit, else the quotation does not match.

An older one has no `log`. It is read as it is, and a replaced log is then told only where the
gate, commit or position disagree.

## Links

A link is held in one record and points from it to a reference: from the later thing back to what
it came from. Nothing is written at the other end. Salon makes a link from what it recorded or
checked, never from a model's words.

| kind | from | to |
|---|---|---|
| taken from | a quoted account, in a `GateQuoted` | the record that finished the step whose words it holds |
| asked about | the person's message, in a Desk's conversation | the quotation |
| shown | a turn of the Desk, in its conversation | the record of each start whose evidence the Desk was given |

A conversation is neither a task nor a plan, so no reference names a record of one. A match that
salon works out as it reads, such as an account matched to a finish by its words, is not a
recorded link and is said to be a match.

## No index

Salon keeps no index of references or links. One could be rebuilt from the logs.
