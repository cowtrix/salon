namespace Salon.Mock;

/// <summary>Long made-up prose in ordinary Markdown, some of it with raw HTML, which a page must show as characters.</summary>
internal static class LongTexts
{
    public static readonly string Description = """
        # Make the export resumable

        A large export that breaks half way **starts over from the first row**. People who export a year of orders lose an hour each time the connection drops, and some of them give up and ask support for the file instead.

        ## What is wanted

        - The export records how far it got, after each batch of rows.
        - A broken export is taken up from the last batch that was *wholly* written.
        - Nothing changes for an export that never breaks: the same file, byte for byte.

        ## Where to look

        The writing is done in `src/Export/Writer.cs`, and the batches are made in `src/Export/Batches.cs`. The record of progress should look something like this:

        ```json
        { "export": "orders-2025", "batch": 41, "bytes": 1048576 }
        ```

        ## How to tell it is done

        1. An export that is stopped after the third batch and started again gives the same file as one that was never stopped.
        2. A record that does not match its file is *not* trusted: the export starts over and says why.

        Do not change the order of the columns. Other tools read the file by position, and there is no test that would catch all of them.
        """.ReplaceLineEndings("\n");

    public static readonly string Role = """
        You are the implementer: change the code so that the task is done, and **only** so far as the task asks, then say what you did.

        Another agent reviews what you write, and a person reads it after that.

        ## Before you write

        - Read the code around the change, and the tests that hold it.
        - Find out whether somebody has already solved the same thing elsewhere in the project.
        - Where what is asked is *not* good for the project, say so rather than working round it.

        ## While you write

        Write as the project writes: its names, its layout, its density. A comment states what the code cannot, such as an invariant that is not obvious:

        ```csharp
        // The record is written after the batch is flushed, never before.
        await file.FlushAsync(cancellation);
        await progress.WriteAsync(batch, cancellation);
        ```

        ## At the end

        Run `build`, then the tests of what you changed. Your last message says:

        1. what you did,
        2. what you left undone and why,
        3. what you could *not* verify.

        Do not report a thing as done because it ought to work. Report it as done when you have seen it work.
        """.ReplaceLineEndings("\n");

    public static readonly string Result = """
        ## What was done

        The export now records its progress after each batch, in a file beside the export. A broken export is taken up from the last batch that was **wholly** written, and anything after that point is cut off before writing goes on.

        - `Writer.cs` flushes each batch before the record is written.
        - `Batches.cs` can begin at a given batch, and no longer assumes it begins at the first.
        - A record that does not match its file is set aside, and the export starts over.

        ## What was left

        The record is *not* cleared away after an export that ends well. It is small, but over a year the folder fills with them. That wants a decision on how long a record is kept, which the task does not make.

        ## What could not be verified

        Nothing here was tried against a network drive. On such a drive a flush may return before the bytes are safe, and then this check would pass while the file is short:

        ```csharp
        if (file.Length < record.Bytes)
        {
            return StartOver("The file is shorter than its record.");
        }
        ```

        One thing for the reviewer: the old progress bar wrote <b>raw HTML</b> into the log, as in <script>alert('progress')</script>. It is gone, and the log holds plain text now.
        """.ReplaceLineEndings("\n");

    /// <summary>A change to Markdown with a paragraph or a step to a line, and a string with nowhere to break.</summary>
    public static readonly string Change = """
        diff --git a/docs/export.md b/docs/export.md
        --- a/docs/export.md
        +++ b/docs/export.md
        @@ -1,7 +1,8 @@
         # Exports

        -A large export writes its rows in batches of a thousand, and records how far it got after each batch, so that a broken run can be taken up where it stopped. The record is kept beside the export and is cleared away when the export ends well. A person who exports a year of orders therefore loses at most a minute when the connection drops, and never has to ask support for the file instead.
        +A large export writes its rows in batches of five hundred, and records how far it got after each batch, so that a broken run can be taken up where it stopped. The record is kept beside the export and is cleared away a week after the export ends well. A person who exports a year of orders therefore loses at most a minute when the connection drops, and never has to ask support for the file instead.

        -1. **Exports record progress.** After a batch is flushed, the writer records the number of the batch and the bytes written so far; the record is written after the flush, never before, so that it never claims more than the file holds.
        +1. **Exports record progress.** After a batch is flushed, the writer records the number of the batch, its checksum and the bytes written so far; the record is written after the flush, never before, so that it never claims more than the file holds.
         2. **A broken export is resumed.** The export reads its record, cuts the file to the bytes recorded and goes on from the next batch, and it starts over where the file is shorter than the record says.
        -See the record at https://exports.example.com/records/2025/orders/batch-000041/checksum/9f8e7d6c5b4a39281706f5e4d3c2b1a09f8e7d6c5b4a39281706f5e4d3c2b1a0
        +See the record at https://exports.example.com/records/2026/orders/batch-000041/checksum/9f8e7d6c5b4a39281706f5e4d3c2b1a09f8e7d6c5b4a39281706f5e4d3c2b1a0
        +
        +ExportRecordsAreKeptForOneWeekAfterTheExportEndsWellAndThenClearedAwayByTheNightlyIndexWhichAlsoLogsWhatItHasClearedSoThatNothingIsLostWithoutATrace
        """.ReplaceLineEndings("\n");

    public static readonly string Escalation = """
        ## The check `test` fails on the plan's branch

        It failed after the export's task was merged, and **failed again** when it was run once more on the same commit. No step of the plan starts while that stands.

        ### What failed

        - `Export.Tests.ResumeTests.A_broken_export_is_taken_up_where_it_stopped`
        - `Export.Tests.ResumeTests.A_record_that_does_not_match_is_not_trusted`

        Both end in the same way:

        ```
        Assert.Equal() Failure: Values differ
        Expected: 1048576
        Actual:   1048064
        ```

        ### What is known

        The task passed its own checks, so the fault comes of the *merge*: another task changed how a row ends, from `\n` to `\r\n`, and the record counts bytes. Neither change is wrong alone.

        The page that reports the export shows the count as <em>bytes written</em>, so a person would see the same short figure.

        ### What is asked

        1. A mend that counts the bytes as they are written, not as they are reckoned.
        2. A test that holds the two changes together.
        """.ReplaceLineEndings("\n");
}
