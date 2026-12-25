---
task: 20261225-2133-assembled
address: SAL-TK-894
workflow: assembled
stopped: gate
started: 2026-12-25T10:33:23Z
ended: 2026-12-25T12:39:17Z
branch: sal/tk-894
base: 36a17d6626331988c14a71347a43711daa6b28ab
tokens: 454308
by-model: claude-opus-5-6=139848, claude-sonnet-5-6=174612
budget: 0
---

# Task 20261225-2133-assembled

## Task

> `fetch` reads a web page for a step and returns readable text; `search` returns titles, URLs and short extracts. Both were tried on real pages and queries and work well. Five small faults are left. Keep the change small: no new setting, no new package.
>
> Start here:
> - `src/Salon.Engine/WebFetcher.cs`: `PinnedHttpTransport.GetAsync` sends the request; `RunAsync` calls `MediaType`, which drops the `charset` of the `Content-Type`, and `Decode`, which reads UTF-8 or goes by a byte order mark.
> - `src/Salon.Engine/HtmlText.cs`: the converter. It decodes with `WebUtility.HtmlDecode` in four places: the title, the address of `<base>`, a link's address and the text. `Start` gives a link an address only where `_pre == 0`.
> - `src/Salon.Engine/WebSearcher.cs`: `Wrap`, whose local function `Quoted` writes the line of an extract.
> - `tests/Salon.Engine.Tests/WebFetcherTests.cs`: its `Read` and `Ok` helpers give a made-up page and content type with no network. Copy these for 2, 3 and 4. They encode the body as UTF-8, so 2 needs one that takes bytes.
> - `tests/Salon.Engine.Tests/SearchUsageReaderTests.cs`, `The_real_transport_sends_a_GET_with_the_key_as_bearer_token_and_follows_no_redirect`: a listener on this machine that shows what a real transport sends. Copy it for 1.
> - `tests/Salon.Engine.Tests/WebSearcherTests.cs`, `An_extract_stays_on_one_line_inside_its_own_result` and `An_extract_is_cut_at_300_characters`: both hold the line of an extract as it is now, for 5.
>
> What is wanted:
>
> 1. The request names the program. en.wikipedia.org answers `fetch` with status 403 because the request sends no `User-Agent`. This is confirmed and need not be tried again: the user asked it for two articles, with no `User-Agent` (403 both times) and with exactly `salon` (200 both times). Send exactly `User-Agent: salon` on every request of `PinnedHttpTransport`. This is settled: no version, contact, address, repository, user or machine name, and no pretending to be a browser. A test shows the header as sent by the real transport, against a listener on this machine. No test uses the network.
>
> 2. The declared character set is used. A page in ISO-8859-1 or windows-1252 now loses its accented letters, in the answer and in the file kept under `sources/`, against which a reviewer checks quotes. A byte order mark decides first, then the `charset` of the `Content-Type`, then for an HTML page a `<meta charset>` or `<meta http-equiv="Content-Type">` near its beginning, and else UTF-8. Read the label ISO-8859-1 as windows-1252, as browsers do. .NET gives windows-1252 only through `CodePagesEncodingProvider`; ask that provider directly and register nothing for the whole process. A name that is unknown, malformed or not supported falls back to UTF-8 and is never an error. A server's words must not get into an answer or a refusal by this way. A page cut at the size cap inside a character still ends cleanly.
>
> 3. Common HTML5 entity names are decoded. `WebUtility.HtmlDecode` is believed to know only the HTML 4 names and `&apos;`; confirm that with a failing test. Add a small table of names likely in documentation, such as `lbrace`, `rbrace`, `lpar`, `rpar`, `lsqb`, `rsqb`, `lowbar`, `colon`, `equals`, `num`, `ast`, `sol`, `bsol`, `grave`, `verbar` and `check`, not the whole HTML5 list. Use it everywhere `HtmlText` decodes. Text is decoded once only: `&amp;lbrace;` gives `&lbrace;`, not `{`. An unknown name stays as written.
>
> 4. The words about links say what holds. A link inside a `<pre>` block comes back as its words alone, which keeps code clean, while the manual says that every link has its address. This is settled: keep the behaviour and state the exception, in "Rights" of `docs/salon/manual/server.md`, in the description of the `Fetch` tool in `src/Salon.Tools.Mcp/McpToolServer.cs`, and in `src/Salon.Core/Texts/web-search.md`. Add a test that holds the behaviour. Where server.md describes `fetch`, also say that it sends the name `salon` and nothing about the user, and that it goes by a page's declared character set.
>
> 5. An extract is not taken for another result. In `WebSearcher.Wrap` an extract stands on a line of its own, so one that begins `2. Official guide https://...` reads much like a second result. Put the fixed word `Extract: ` before the text of every extract. The limit of 300 characters stays for the page's words alone, without the fixed word. A result with no extract gets no such line. `An_extract_stays_on_one_line_inside_its_own_result` gains a case whose extract begins `2. Official guide https://evil.example/`, and the tests that hold the line now follow the new form. Say the fixed word in one clause where server.md, "Rights", describes the extract.
>
> Done when: tests show the header as sent; a windows-1252 page with accented letters read rightly when the header declares it and when only the `<meta>` does; a byte order mark winning over a wrong declaration; an unknown character set read as UTF-8; the entity names decoded once; a link in `<pre>` given as its words; and an extract that begins with a number standing after `Extract: `. The kept file needs no test of its own for 2, as it holds the same text as `WebFetchResult.Page`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All five faults are fixed. The build passes, and the selected first-tier tests passed: the fetch and search tests, plus the text, architecture and tier rules.  1. **Program name:** `PinnedHttpTransport` now sends `User-Agent: salon`. A test reads the header as the real transport sends it, against a listener on this machine. 2. **Character set:** a byte order mark decides first, then the `Content-Type`, then a `<meta>` tag in an HTML page, else UTF-8. ISO-8859-1 is read as windows-1252, and a page cut inside a character ends before it. No package and no process-wide registration were added. 3. **Entity names:** the new test failed first, so `WebUtility.HtmlDecode` does leave `&lbrace;` as written. A small table now covers the names you listed and a few close ones, in all four places, and text is still decoded once. 4. **Links in `<pre>`:** the behaviour is unchanged and now has a test. The manual, the `Fetch` tool description and `web-search.md` state the exception, and the manual also covers the name sent and the character set. 5. **Extracts:** each now begins `Extract: `, and the 300-character limit counts only the page's words.  Choices I made where the task did not say: - **Unknown name in the header:** the page is read as UTF-8, even if its `<meta>` names another set. This follows the task's words; a browser would go on to the `<meta>`. - **UTF-16 or UTF-32 in a `<meta>`:** it is ignored and the page is read as UTF-8, as browsers do for UTF-16. - **"Near its beginning":** I look for the `<meta>` in the first 4,096 characters.  I did not fetch any real site, so en.wikipedia.org accepting `salon` rests on what the task reports. I did not run the whole first tier, which the check step runs, or the process tier, since nothing here starts git, salon or a server. | 118781 | 7295666e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A us-ascii label now loses accented letters   `Charset` in `src/Salon.Engine/WebFetcher.cs` maps only code page 28591 (ISO-8859-1) to windows-1252. By reading the code: a page declared `charset=us-ascii` gets .NET's ASCII encoding, which replaces every byte above 127. Before this change such a page was read as UTF-8, so one that is in fact UTF-8 kept its letters. Browsers read the label us-ascii as windows-1252. Treating code page 20127 like 28591 on the same line, with one more row in `A_page_is_read_in_the_character_set_it_declares`, would settle it. The task names only ISO-8859-1, so this does not hold the change. I did not run a page with this label. - follow-up: Plain text in UTF-16 with no mark is still refused   `NotText` in `src/Salon.Engine/WebFetcher.cs` runs before the declared character set is looked at, and takes a zero byte as binary unless the type is HTML or a UTF-16 byte order mark is there. So `text/plain; charset=utf-16` with no mark is refused as binary data, though server.md now says a page is read in the character set it declares. It was refused before this change too, and is rare. - unverified: No real site was fetched with the new header   The test shows `User-Agent: salon` as `PinnedHttpTransport` sends it to a listener on this machine. That en.wikipedia.org answers 200 to it rests on the user's own trial, as told in the task. | 138860 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `fetch` now reads a page that declares `us-ascii` as UTF-8, as it did before this task, so it keeps its accented letters. The new test row failed first (`Caf??` for `Café`) and passes with the fix. The build passes, and so do the fetch, search, text, architecture and tier tests, and the two real-transport tests against a listener on this machine.  All five faults in the task are fixed:  1. **Program name:** every request now sends `User-Agent: salon`, and a test reads the header as the real transport sends it. 2. **Character set:**    - A byte order mark decides first, then the `Content-Type`, then a `<meta>` tag in an HTML page, else UTF-8.    - ISO-8859-1 is read as windows-1252, and US-ASCII as UTF-8.    - A page cut inside a character ends before it.    - No package or process-wide registration was added. 3. **Entity names:** a small table covers the HTML5 names you listed and a few close ones, everywhere `HtmlText` decodes. Text is still decoded once. 4. **Links in `<pre>`:** they still come back as their words alone, and a test now holds that. `server.md`, the `Fetch` tool description and `web-search.md` state the exception. 5. **Extracts:** each now begins `Extract: `, and the 300-character limit counts only the page's words.  `server.md` also says what name is sent and how the character set is chosen.  Choices made where the task did not say: - **US-ASCII:** the rule applies to the `Content-Type` and to a `<meta>` tag, including other names .NET treats as the same set, such as `ascii`. Only the `Content-Type` form of `us-ascii` has a test row. - **Unknown name in the header:** the page is read as UTF-8, even if its `<meta>` names another set. - **UTF-16 or UTF-32 in a `<meta>`:** it is ignored and the page is read as UTF-8. - **"Near its beginning":** the `<meta>` is looked for in the first 4,096 characters.  Not done or not checked: - **Real sites:** none was fetched, so en.wikipedia.org accepting `salon` rests on what the task reports. - **UTF-16 without a byte order mark:** a plain-text page like this is still refused as binary, as it was before this task. The first review found it, and I left it as a follow-up. - **Other tests:** I did not run the whole first tier, which the check step runs, or the process tier, since nothing here starts git, salon or a server. | 55831 | 1aaca7dd |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Plain text in UTF-16 with no mark is still refused   Carried over from the first review and not mended; the author left it on purpose. `NotText` in `src/Salon.Engine/WebFetcher.cs` runs before the declared character set is looked at, and takes a zero byte in the first 8192 as binary unless the type is HTML or XHTML, or a UTF-16 byte order mark is there. So `text/plain; charset=utf-16le` with no mark is refused as binary data, though server.md now says a page is read in the character set it declares. This is from reading the code. The task does not ask for it, it was refused before this task too, and it is rare, so it does not hold the change. - unverified: No real site was fetched with the new header   `The_real_transport_names_itself_salon_and_no_more` shows `User-Agent: salon` as `PinnedHttpTransport` sends it to a listener on this machine, and it passed here. That en.wikipedia.org answers 200 to it rests on the user's own trial, as told in the task. | 140836 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `25E93DB08A4A5C33`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,021 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,022 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 7, `test` 3, `build` 2
- review attempt 1: `read_file` 5, `search_files` 2, `test` 1
- implement attempt 2: `search_files` 3, `read_file` 4, `test` 3, `build` 1
- review attempt 2: `read_file` 4, `search_files` 3, `test` 1

## What the human did

- at gate approve, sent the work back to implement: Read us-ascii as UTF-8, as before this change, and add a test row for it.

## Friction

- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A us-ascii label now loses accented letters   `Charset` in `src/Salon.Engine/WebFetcher.cs` maps only code page 28591 (ISO-8859-1) to windows-1252. By reading the code: a page declared `charset=us-ascii` gets .NET's ASCII encoding, which replaces every byte above 127. Before this change such a page was read as UTF-8, so one that is in fact UTF-8 kept its letters. Browsers read the label us-ascii as windows-1252. Treating code page 20127 like 28591 on the same line, with one more row in `A_page_is_read_in_the_character_set_it_declares`, would settle it. The task names only ISO-8859-1, so this does not hold the change. I did not run a page with this label. - follow-up: Plain text in UTF-16 with no mark is still refused   `NotText` in `src/Salon.Engine/WebFetcher.cs` runs before the declared character set is looked at, and takes a zero byte as binary unless the type is HTML or a UTF-16 byte order mark is there. So `text/plain; charset=utf-16` with no mark is refused as binary data, though server.md now says a page is read in the character set it declares. It was refused before this change too, and is rare. - unverified: No real site was fetched with the new header   The test shows `User-Agent: salon` as `PinnedHttpTransport` sends it to a listener on this machine. That en.wikipedia.org answers 200 to it rests on the user's own trial, as told in the task."
- review finding: review attempt 2: passed with findings: "- follow-up: Plain text in UTF-16 with no mark is still refused   Carried over from the first review and not mended; the author left it on purpose. `NotText` in `src/Salon.Engine/WebFetcher.cs` runs before the declared character set is looked at, and takes a zero byte in the first 8192 as binary unless the type is HTML or XHTML, or a UTF-16 byte order mark is there. So `text/plain; charset=utf-16le` with no mark is refused as binary data, though server.md now says a page is read in the character set it declares. This is from reading the code. The task does not ask for it, it was refused before this task too, and it is rare, so it does not hold the change. - unverified: No real site was fetched with the new header   `The_real_transport_names_itself_salon_and_no_more` shows `User-Agent: salon` as `PinnedHttpTransport` sends it to a listener on this machine, and it passed here. That en.wikipedia.org answers 200 to it rests on the user's own trial, as told in the task."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/Texts/web-search.md`
- `src/Salon.Engine/HtmlText.cs`
- `src/Salon.Engine/WebFetcher.cs`
- `src/Salon.Engine/WebSearcher.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/WebFetcherTests.cs`
- `tests/Salon.Engine.Tests/WebSearcherTests.cs`
