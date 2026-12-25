# Turn cost baseline

What `salon measure --turns` gives on this repository for the turns of plans' owners and the Desk. "Measuring turns" in
`commands.md` has the definitions. The figures show association, not cause.

## Before any change

- **Date:** 2026-12-25.
- **Build that ran the command:** the branch of SAL-PL-83 at `b27e049c`, built from source.
- **Ranges:** the seven days from 2026-12-18, and everything before 2026-12-25, in UTC.
- **Left out below:** the part for each plan's owner, and the definitions the command prints. The commands print both
  again, as the ranges have ended.

| In the seven days | Owners | Desk |
|---|---|---|
| Turns | 604 | 59 |
| Fresh tokens | 9,840,900 | 2,717,164 |
| Turns after a break | 33 | 14 |
| Fresh tokens in them | 3,050,557 | 1,304,381 |
| Of it, the old session read again | 2,687,475 | 982,196 |
| Median fresh tokens of a turn after a break | 74,445 | 94,613 |
| Median fresh tokens of a turn that began a session | 31,525 | 37,291 |
| Estimate of the saving, fresh tokens | 1,416,377 | 802,501 |

- **The session is kept for an hour.** Of the turns after more than an hour whose session's size is known, 47 of 47
  reached 80% of the earlier session in the seven days, and 147 of 150 over all. Of those after a shorter break, 10 of
  566 did in the seven days. The records of the Claude Code sessions of the Desk and of the owners of SAL-PL-80 and
  SAL-PL-81 agree: each cache write in them is for one hour.
- **The estimate is about 18% of all fresh tokens of the seven days.** It takes a new session to cost what one costs
  now. A new session in the middle of a plan may have more to read again than that, or less.
- **The Desk's other fresh tokens are mostly old.** Over all, turns that are neither after a break, nor new, nor
  compressed took 11,333,191. In the seven days they took 653,364.

```
salon measure --turns --since 2026-12-18 --until 2026-12-25
```

```
Measure of the turns of this repository's conversations, 663 in range.
Time used for the dates: when the turn began, in UTC.
Dates: since 2026-12-18 00:00Z (inclusive), until 2026-12-25 00:00Z (exclusive).

== Left out of every figure ==
Conversations whose log could not be read to its end: none

== Owners ==
Turns: 604.
Fresh tokens: 9840900. Weighted tokens: 15283280.
Turns after a break: 33. Over an hour and cannot be judged: 1.
Fresh tokens in turns after a break: 3050557.
Old session read again: 2687475.
Turns after a break told only of a merge, an expected cost passed or an unchanged check: 10.

== Desk ==
Turns: 59.
Fresh tokens: 2717164. Weighted tokens: 3722154.
Turns after a break: 14. Over an hour and cannot be judged: 1.
Fresh tokens in turns after a break: 1304381.
Old session read again: 982196.
Turns after a break told only of a merge, an expected cost passed or an unchanged check: 0.

== Specialists ==
Turns: 0.
Fresh tokens: 0. Weighted tokens: 0.
Turns after a break: 0.
Fresh tokens in turns after a break: 0.
Old session read again: 0.
Turns after a break told only of a merge, an expected cost passed or an unchanged check: 0.

== Turns by length of break: claude-code ==
Began a session, with no break: 48 turns.
Break under 5 minutes: 211 turns, 3 reached 80% of the earlier session.
Break of 5 to 15 minutes: 174 turns, 5 reached 80% of the earlier session.
Break of 15 to 60 minutes: 181 turns, 2 reached 80% of the earlier session.
Break over 60 minutes: 49 turns, 47 reached 80% of the earlier session. Cannot be judged: 2 with no known size of the session, 0 with no recorded usage.

== Split of fresh tokens: Owners ==
After a break: 33 turns, fresh tokens 3050557, output tokens 87680, tool calls 187.
Began a session: 36 turns, fresh tokens 2053913, output tokens 212938, tool calls 582.
Compressed: 20 turns, fresh tokens 1569497, output tokens 133165, tool calls 391.
The rest: 515 turns, fresh tokens 3166933, output tokens 810005, tool calls 1422.
  told of salon's lines only, break under 5 minutes: 187 turns, fresh tokens 962585, output tokens 264927, tool calls 480.
  told of salon's lines only, break of 5 to 15 minutes: 160 turns, fresh tokens 1168147, output tokens 293434, tool calls 555.
  told of salon's lines only, break of 15 to 60 minutes: 162 turns, fresh tokens 1014815, output tokens 240006, tool calls 374.
  told of the person's words, break under 5 minutes: 3 turns, fresh tokens 5501, output tokens 2828, tool calls 5.
  told of the person's words, break of 5 to 15 minutes: 3 turns, fresh tokens 15885, output tokens 8810, tool calls 8.

== Split of fresh tokens: Desk ==
After a break: 14 turns, fresh tokens 1304381, output tokens 49208, tool calls 133.
Began a session: 12 turns, fresh tokens 561332, output tokens 38500, tool calls 128.
Compressed: 3 turns, fresh tokens 198087, output tokens 26910, tool calls 74.
The rest: 30 turns, fresh tokens 653364, output tokens 136124, tool calls 308.
  escalation, break under 5 minutes: 1 turns, fresh tokens 22768, output tokens 3727, tool calls 12.
  escalation, break of 15 to 60 minutes: 3 turns, fresh tokens 48920, output tokens 10014, tool calls 26.
  nudge, break under 5 minutes: 1 turns, fresh tokens 2429, output tokens 1791, tool calls 2.
  told of salon's lines only, break under 5 minutes: 1 turns, fresh tokens 3726, output tokens 1515, tool calls 4.
  told of salon's lines only, break of 15 to 60 minutes: 1 turns, fresh tokens 4129, output tokens 1865, tool calls 3.
  told of the person's words, break under 5 minutes: 10 turns, fresh tokens 211740, output tokens 49013, tool calls 104.
  told of the person's words, break of 5 to 15 minutes: 4 turns, fresh tokens 65387, output tokens 15791, tool calls 32.
  told of the person's words, break of 15 to 60 minutes: 8 turns, fresh tokens 200570, output tokens 42005, tool calls 99.
  told of the person's words, break over 60 minutes: 1 turns, fresh tokens 93695, output tokens 10403, tool calls 26.

== Split of fresh tokens: Specialists ==
After a break: 0 turns, fresh tokens 0, output tokens 0, tool calls 0.
Began a session: 0 turns, fresh tokens 0, output tokens 0, tool calls 0.
Compressed: 0 turns, fresh tokens 0, output tokens 0, tool calls 0.
The rest: 0 turns, fresh tokens 0, output tokens 0, tool calls 0.

== Estimate of the saving ==
Owners: median fresh tokens of a turn that began a session 31524.5 (36 turns), of a turn after a break 74445 (33 turns). Estimate of the saving: 1416376.5.
Desk: median fresh tokens of a turn that began a session 37291 (12 turns), of a turn after a break 94612.5 (14 turns). Estimate of the saving: 802501.
Specialists: median fresh tokens of a turn that began a session n/a (0 turns), of a turn after a break n/a (0 turns). Estimate of the saving: n/a.```

```
salon measure --turns --until 2026-12-25
```

```
Measure of the turns of this repository's conversations, 1563 in range.
Time used for the dates: when the turn began, in UTC.
Dates: since the beginning (inclusive), until 2026-12-25 00:00Z (exclusive).

== Left out of every figure ==
Conversations whose log could not be read to its end: none

== Owners ==
Turns: 1349.
Fresh tokens: 23958787. Weighted tokens: 30584189.
Turns after a break: 102. Over an hour and cannot be judged: 1.
Fresh tokens in turns after a break: 10097060.
Old session read again: 9119328.
Turns after a break told only of a merge, an expected cost passed or an unchanged check: 27.

== Desk ==
Turns: 214.
Fresh tokens: 16762134. Weighted tokens: 18324451.
Turns after a break: 45. Over an hour and cannot be judged: 16.
Fresh tokens in turns after a break: 4191139.
Old session read again: 3220954.
Turns after a break told only of a merge, an expected cost passed or an unchanged check: 0.

== Specialists ==
Turns: 0.
Fresh tokens: 0. Weighted tokens: 0.
Turns after a break: 0.
Fresh tokens in turns after a break: 0.
Old session read again: 0.
Turns after a break told only of a merge, an expected cost passed or an unchanged check: 0.

== Turns by length of break: no recorded provider ==
Began a session, with no break: 1 turns.
Break under 5 minutes: 0 turns, 0 reached 80% of the earlier session.
Break of 5 to 15 minutes: 0 turns, 0 reached 80% of the earlier session.
Break of 15 to 60 minutes: 2 turns, unknown reached 80% of the earlier session. Cannot be judged: 2 with no known size of the session, 0 with no recorded usage.
Break over 60 minutes: 3 turns, unknown reached 80% of the earlier session. Cannot be judged: 3 with no known size of the session, 0 with no recorded usage.

== Turns by length of break: claude-code ==
Began a session, with no break: 104 turns.
Break under 5 minutes: 481 turns, 14 reached 80% of the earlier session. Cannot be judged: 22 with no known size of the session, 0 with no recorded usage.
Break of 5 to 15 minutes: 378 turns, 20 reached 80% of the earlier session. Cannot be judged: 8 with no known size of the session, 0 with no recorded usage.
Break of 15 to 60 minutes: 430 turns, 15 reached 80% of the earlier session. Cannot be judged: 10 with no known size of the session, 0 with no recorded usage.
Break over 60 minutes: 164 turns, 147 reached 80% of the earlier session. Cannot be judged: 14 with no known size of the session, 0 with no recorded usage.

== Split of fresh tokens: Owners ==
After a break: 102 turns, fresh tokens 10097060, output tokens 221292, tool calls 489.
Began a session: 79 turns, fresh tokens 3991703, output tokens 392700, tool calls 1075.
Compressed: 43 turns, fresh tokens 2544941, output tokens 232121, tool calls 679.
The rest: 1125 turns, fresh tokens 7325083, output tokens 1580697, tool calls 3176.
  told of salon's lines only, break under 5 minutes: 392 turns, fresh tokens 2683137, output tokens 608661, tool calls 1285.
  told of salon's lines only, break of 5 to 15 minutes: 338 turns, fresh tokens 2120286, output tokens 463264, tool calls 955.
  told of salon's lines only, break of 15 to 60 minutes: 380 turns, fresh tokens 2326309, output tokens 458734, tool calls 831.
  told of salon's lines only, break over 60 minutes: 1 turns, fresh tokens 0, output tokens 0, tool calls 0.
  told of the person's words, break under 5 minutes: 7 turns, fresh tokens 109724, output tokens 25750, tool calls 69.
  told of the person's words, break of 5 to 15 minutes: 3 turns, fresh tokens 15885, output tokens 8810, tool calls 8.
  told of the person's words, break of 15 to 60 minutes: 4 turns, fresh tokens 69742, output tokens 15478, tool calls 28.

== Split of fresh tokens: Desk ==
After a break: 45 turns, fresh tokens 4191139, output tokens 150027, tool calls 397.
Began a session: 26 turns, fresh tokens 991915, output tokens 71287, tool calls 231.
Compressed: 4 turns, fresh tokens 245889, output tokens 28071, tool calls 75.
The rest: 139 turns, fresh tokens 11333191, output tokens 558684, tool calls 832.
  escalation, break under 5 minutes: 1 turns, fresh tokens 22768, output tokens 3727, tool calls 12.
  escalation, break of 15 to 60 minutes: 3 turns, fresh tokens 48920, output tokens 10014, tool calls 26.
  nudge, break under 5 minutes: 1 turns, fresh tokens 2429, output tokens 1791, tool calls 2.
  told of salon's lines only, break under 5 minutes: 13 turns, fresh tokens 96766, output tokens 27656, tool calls 59.
  told of salon's lines only, break of 5 to 15 minutes: 6 turns, fresh tokens 1232992, output tokens 10271, tool calls 13.
  told of salon's lines only, break of 15 to 60 minutes: 9 turns, fresh tokens 1206031, output tokens 25720, tool calls 45.
  told of salon's lines only, break over 60 minutes: 4 turns, fresh tokens 299666, output tokens 3152, tool calls 7.
  told of the person's words, break under 5 minutes: 47 turns, fresh tokens 597972, output tokens 219138, tool calls 282.
  told of the person's words, break of 5 to 15 minutes: 18 turns, fresh tokens 2684394, output tokens 80069, tool calls 93.
  told of the person's words, break of 15 to 60 minutes: 24 turns, fresh tokens 3143336, output tokens 129210, tool calls 208.
  told of the person's words, break over 60 minutes: 13 turns, fresh tokens 1997917, output tokens 47936, tool calls 85.

== Split of fresh tokens: Specialists ==
After a break: 0 turns, fresh tokens 0, output tokens 0, tool calls 0.
Began a session: 0 turns, fresh tokens 0, output tokens 0, tool calls 0.
Compressed: 0 turns, fresh tokens 0, output tokens 0, tool calls 0.
The rest: 0 turns, fresh tokens 0, output tokens 0, tool calls 0.

== Estimate of the saving ==
Owners: median fresh tokens of a turn that began a session 36075 (79 turns), of a turn after a break 97691 (102 turns). Estimate of the saving: 6284832.
Desk: median fresh tokens of a turn that began a session 35057 (26 turns), of a turn after a break 91834 (45 turns). Estimate of the saving: 2554965.
Specialists: median fresh tokens of a turn that began a session n/a (0 turns), of a turn after a break n/a (0 turns). Estimate of the saving: n/a.```
