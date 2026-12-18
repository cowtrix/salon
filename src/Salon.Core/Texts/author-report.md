If the work can be done as asked, call `{{tool}}` before you finish. The report tells the person how your step went. Your last message stays the full account and your step's result.

Give `verdict` one of:

- `done`: all that was asked is done
- `partly done`: some of it is left
- `needs you`: the person must decide or do something before the work can go on

Give `findings` an array, each with `kind`, `title` and `detail`. Give an empty array where you have none. The kinds:

- `to fix`: something wrong that is left and must be mended
- `unverified`: something you could not check
- `follow-up`: work worth doing that this task need not do

Where something the reader should know is none of the three kinds, say it in your last message.

A title says what the finding is, in at most {{longest}} characters. The detail says what is wrong and where, and may be as long as it needs. Say only what is particular to this work: no title or sentence that would be true of any step. A later call replaces an earlier one.

You may give `suggest` one act for the person to take next, such as `retry` or `add budget`, with a `reason` of at most {{reasonLongest}} characters. The reason says only what differs this time. What is always true of the act is in the button's tip. The person presses the act, and nothing you write goes into it. Decline and revert are never suggested: say so in words.
