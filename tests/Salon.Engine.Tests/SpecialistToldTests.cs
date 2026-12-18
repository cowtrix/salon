using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>What a Specialist's session is told of its granted workflows and of where its sources stand.</summary>
public sealed class SpecialistToldTests : IDisposable
{
    private const string Key = "atlas";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>
        {
            ["concepts"] = new() { Paths = ["notes/concepts/**"] },
            ["manual"] = new() { Paths = ["docs/salon/manual/**"] },
        },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private void Define(string name, string territory, string workflows, string sources = "")
    {
        _repo.Write($"docs/salon/specialists/{name}.json", $$"""
            { "name": "{{name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "{{territory}}",
              "workflows": [{{workflows}}], "sources": [{{sources}}], "cap": 800 }
            """);
        _repo.Commit("define");
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, name, activations.Look(Repository, name).Difference!).Refusal);
    }

    private SpecialistRoom Room(string name) => TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, name, "model-a", _repo.Source);

    private async Task<string> Turn(SpecialistRoom room, FakeProvider provider, string said)
    {
        var host = TestEngine.Conversations(provider);
        host.Say(room.Settings, ConversationState.Human, said);
        Assert.True(await host.RunTurnAsync(room.Settings));
        return provider.Turns[^1].Message;
    }

    private static string Short(string commit) => commit[..Math.Min(12, commit.Length)];

    [Fact]
    public async Task A_built_in_and_a_file_workflow_are_told_with_their_kind_and_where_they_write_within_the_grant()
    {
        var direct = Templates.Load("direct");
        var mine = direct with
        {
            Id = "mine.json",
            Steps = [.. direct.Steps.Select(s => s.Kind == StepKind.Author ? s with { WriteScope = ["docs/salon/manual/api/**", "src/**"] } : s)],
        };
        _repo.Write("docs/salon/workflows/mine.json", SalonJson.Serialize(mine));
        _repo.Commit("workflow");
        Define("writer", "manual", "\"docs\", \"mine.json\"");
        Define("elsewhere", "concepts", "\"docs\"");

        var writer = await Turn(Room("writer"), new FakeProvider(new FakeScript { Sessions = _sessions.Path }), "hello");
        var elsewhere = await Turn(Room("elsewhere"), new FakeProvider(new FakeScript { Sessions = _sessions.Path }), "hello");

        var builtIn = writer.Split('\n').Single(l => l.Contains("`docs`,", StringComparison.Ordinal));
        Assert.Contains("built in", builtIn);
        Assert.Contains("writes within your territory at `docs/salon/manual/**`", builtIn);
        var file = writer.Split('\n').Single(l => l.Contains("`mine.json`,", StringComparison.Ordinal));
        Assert.Contains("a file of the repository's own", file);
        Assert.Contains("at `docs/salon/manual/api/**`.", file);
        Assert.DoesNotContain("src/**", file);
        Assert.Contains("writes nowhere within your territory", elsewhere.Split('\n').Single(l => l.Contains("`docs`,", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task A_turn_is_told_the_branch_and_commit_and_the_last_change_of_each_source_and_what_changed_since_the_turn_before()
    {
        _repo.Write("notes/concepts/a.md", "one\n");
        _repo.Write("notes/concepts/b.md", "one\n");
        _repo.Commit("sources");
        var first = _repo.Head();
        Define("writer", "concepts", "\"docs\"", "\"notes/concepts/a.md\", \"notes/concepts/b.md\"");
        var room = Room("writer");
        var provider = new FakeProvider(new FakeScript { Sessions = _sessions.Path });

        var one = await Turn(room, provider, "hello");
        _repo.Write("notes/concepts/a.md", "two\n");
        _repo.Commit("change a");
        var second = _repo.Head();
        var two = await Turn(room, provider, "again");

        Assert.Contains($"at commit `{Short(_repo.Head())}`", two);
        Assert.Contains("on the branch `", two);
        Assert.Equal(Short(first), SourceLine(one, "a.md").Split('`')[3]);
        Assert.DoesNotContain("changed since", one);
        Assert.Contains($"`{Short(second)}`, changed since your last turn, when it was `{Short(first)}`", SourceLine(two, "a.md"));
        Assert.EndsWith($"`{Short(first)}`", SourceLine(two, "b.md"));
    }

    [Fact]
    public async Task A_change_is_still_marked_at_the_retry_of_a_turn_that_failed()
    {
        _repo.Write("notes/concepts/a.md", "one\n");
        _repo.Commit("source");
        var first = _repo.Head();
        Define("writer", "concepts", "\"docs\"", "\"notes/concepts/a.md\"");
        var room = Room("writer");
        await Turn(room, new FakeProvider(new FakeScript { Sessions = _sessions.Path }), "hello");
        _repo.Write("notes/concepts/a.md", "two\n");
        _repo.Commit("change a");
        var second = _repo.Head();

        var failing = new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [new FakeReply { When = "again", Succeeded = false }] });
        var host = TestEngine.Conversations(failing);
        host.Say(room.Settings, ConversationState.Human, "again");
        await host.RunTurnAsync(room.Settings);
        var retry = new FakeProvider(new FakeScript { Sessions = _sessions.Path });
        host = TestEngine.Conversations(retry);
        Assert.True(await host.RunTurnAsync(room.Settings));

        var marked = $"`{Short(second)}`, changed since your last turn, when it was `{Short(first)}`";
        Assert.Contains(marked, SourceLine(failing.Turns[^1].Message, "a.md"));
        Assert.Contains(marked, SourceLine(retry.Turns[^1].Message, "a.md"));
    }

    [Fact]
    public void A_source_older_than_the_commits_looked_at_is_marked_when_it_changes_between_turns()
    {
        _repo.Write("notes/concepts/a.md", "one\n");
        _repo.Commit("source");
        for (var i = 0; i < 205; i++)
        {
            _repo.Write($"other/{i}.txt", "x\n");
            _repo.Commit($"other {i}");
        }

        var sources = new SpecialistSources(Repository, Path.Combine(_data.Path, "old"), ["notes/concepts/a.md"]);
        var one = sources.Told(ConversationState.Initial);
        _repo.Write("other/more.txt", "x\n");
        _repo.Commit("other");
        var unchanged = sources.Told(ConversationState.Initial with { AnsweredUpTo = 1 });
        _repo.Write("notes/concepts/a.md", "two\n");
        _repo.Commit("change a");
        var two = sources.Told(ConversationState.Initial with { AnsweredUpTo = 2 });

        Assert.Contains("last changed before", one);
        Assert.Contains("last changed before", unchanged);
        Assert.DoesNotContain("changed since", unchanged);
        Assert.Contains($"`{Short(_repo.Head())}`, changed since your last turn", SourceLine(two, "a.md"));
    }

    [Fact]
    public void A_source_changed_before_more_than_the_commits_looked_at_came_after_is_marked_and_the_mark_stays_until_a_turn_answers()
    {
        _repo.Write("notes/concepts/a.md", "one\n");
        _repo.Commit("source");
        var first = _repo.Head();
        var sources = new SpecialistSources(Repository, Path.Combine(_data.Path, "far"), ["notes/concepts/a.md"]);
        sources.Told(ConversationState.Initial);
        _repo.Write("notes/concepts/a.md", "two\n");
        _repo.Commit("change a");
        for (var i = 0; i < 205; i++)
        {
            _repo.Write($"other/{i}.txt", "x\n");
            _repo.Commit($"other {i}");
        }

        var two = sources.Told(ConversationState.Initial with { AnsweredUpTo = 1 });
        var retry = sources.Told(ConversationState.Initial with { AnsweredUpTo = 1 });
        var three = sources.Told(ConversationState.Initial with { AnsweredUpTo = 2 });

        Assert.Contains("changed since your last turn", SourceLine(two, "a.md"));
        Assert.Contains($"`{Short(first)}`", SourceLine(two, "a.md"));
        Assert.Contains("changed since your last turn", SourceLine(retry, "a.md"));
        Assert.DoesNotContain("changed since", three);
    }

    [Fact]
    public void A_source_that_was_not_in_the_commit_at_the_last_turn_is_marked_when_more_than_the_commits_looked_at_came_after_it_was_added()
    {
        var sources = new SpecialistSources(Repository, Path.Combine(_data.Path, "added"), ["notes/concepts/a.md"]);
        var one = sources.Told(ConversationState.Initial);
        _repo.Write("notes/concepts/a.md", "one\n");
        _repo.Commit("add a");
        for (var i = 0; i < 205; i++)
        {
            _repo.Write($"other/{i}.txt", "x\n");
            _repo.Commit($"other {i}");
        }

        var two = sources.Told(ConversationState.Initial with { AnsweredUpTo = 1 });
        var three = sources.Told(ConversationState.Initial with { AnsweredUpTo = 2 });

        Assert.Contains("not in this commit", one);
        Assert.Contains("changed since your last turn", SourceLine(two, "a.md"));
        Assert.DoesNotContain("changed since", three);
    }

    [Fact]
    public void A_source_is_marked_when_the_commit_last_told_is_gone_from_the_repository()
    {
        _repo.Write("notes/concepts/a.md", "one\n");
        _repo.Commit("source");
        for (var i = 0; i < 205; i++)
        {
            _repo.Write($"other/{i}.txt", "x\n");
            _repo.Commit($"other {i}");
        }

        var folder = Path.Combine(_data.Path, "gone");
        var sources = new SpecialistSources(Repository, folder, ["notes/concepts/a.md"]);
        sources.Told(ConversationState.Initial);
        File.WriteAllText(Path.Combine(folder, SpecialistSources.RecordFile),
            """{ "answered": 0, "head": "0123456789abcdef0123456789abcdef01234567", "before": {}, "now": { "notes/concepts/a.md": "" } }""");

        var two = sources.Told(ConversationState.Initial with { AnsweredUpTo = 1 });

        Assert.Contains("changed since your last turn", SourceLine(two, "a.md"));
    }

    [Fact]
    public void A_refusal_between_two_turns_marks_nothing_that_the_turn_that_answered_was_told()
    {
        _repo.Write("notes/concepts/a.md", "one\n");
        _repo.Commit("source");
        var sources = new SpecialistSources(Repository, Path.Combine(_data.Path, "refused"), ["notes/concepts/a.md"]);
        sources.Told(ConversationState.Initial);
        _repo.Write("notes/concepts/a.md", "two\n");
        _repo.Commit("change a");
        var second = sources.Told(ConversationState.Initial with { AnsweredUpTo = 1 });
        var third = sources.Told(ConversationState.Initial with { AnsweredUpTo = 2, LastProblem = "at the limit" });

        Assert.Contains("changed since your last turn", second);
        Assert.DoesNotContain("changed since", third);
    }

    [Fact]
    public void A_pattern_is_told_with_each_file_it_matches_and_which_were_changed_added_or_deleted_since_the_turn_before()
    {
        _repo.Write("notes/concepts/a.md", "one\n");
        _repo.Write("notes/concepts/b.md", "one\n");
        _repo.Write("notes/concepts/deep/c.md", "one\n");
        _repo.Write("notes/concepts/other.txt", "one\n");
        _repo.Commit("sources");
        var first = _repo.Head();
        var sources = new SpecialistSources(Repository, Path.Combine(_data.Path, "pattern"), ["notes/concepts/**/*.md"]);
        var one = sources.Told(ConversationState.Initial);
        _repo.Write("notes/concepts/a.md", "two\n");
        File.Delete(Path.Combine(_repo.Root, "notes/concepts/b.md"));
        _repo.Write("notes/concepts/d.md", "one\n");
        _repo.Commit("change");
        var second = _repo.Head();
        var two = sources.Told(ConversationState.Initial with { AnsweredUpTo = 1 });
        var retry = sources.Told(ConversationState.Initial with { AnsweredUpTo = 1 });
        var three = sources.Told(ConversationState.Initial with { AnsweredUpTo = 2 });

        Assert.EndsWith($"`{Short(first)}`", SourceLine(one, "deep/c.md"));
        Assert.DoesNotContain("other.txt", one);
        Assert.DoesNotContain("since your last turn", one);
        foreach (var told in new[] { two, retry })
        {
            Assert.Contains($"`{Short(second)}`, changed since your last turn, when it was `{Short(first)}`", SourceLine(told, "a.md"));
            Assert.Contains($"gone since your last turn, when it was `{Short(first)}`", SourceLine(told, "b.md"));
            Assert.Contains($"`{Short(second)}`, added since your last turn", SourceLine(told, "d.md"));
            Assert.EndsWith($"`{Short(first)}`", SourceLine(told, "deep/c.md"));
        }

        Assert.DoesNotContain("since your last turn", three);
        Assert.DoesNotContain("b.md", three);
    }

    [Fact]
    public void A_pattern_of_many_files_names_those_that_changed_and_counts_the_rest_with_their_newest_commit()
    {
        for (var i = 0; i < 30; i++)
        {
            _repo.Write($"notes/concepts/{i:00}.md", "one\n");
        }

        _repo.Commit("sources");
        _repo.Write("notes/concepts/01.md", "two\n");
        _repo.Commit("change 01");
        var newest = _repo.Head();
        var sources = new SpecialistSources(Repository, Path.Combine(_data.Path, "many"), ["notes/concepts/**"]);
        var one = sources.Told(ConversationState.Initial);
        _repo.Write("notes/concepts/02.md", "two\n");
        _repo.Commit("change 02");
        var two = sources.Told(ConversationState.Initial with { AnsweredUpTo = 1 });

        Assert.DoesNotContain("01.md", one);
        Assert.Contains($"30 files, the newest commit among them `{Short(newest)}`", one);
        Assert.Contains("changed since your last turn", SourceLine(two, "02.md"));
        Assert.DoesNotContain("01.md", two);
        Assert.Contains($"29 other files, the newest commit among them `{Short(newest)}`", two);
    }

    private static string SourceLine(string message, string file) =>
        message.Split('\n').Select(l => l.Trim()).Single(l => l.StartsWith($"- `notes/concepts/{file}`", StringComparison.Ordinal));
}
