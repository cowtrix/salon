using System.Reflection;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

public class DeskProposalWritesTests
{
    private sealed class Unlisting(ISourceControl inner) : ISourceControl
    {
        public IRepository Open(string folder, Signature author)
        {
            var proxy = DispatchProxy.Create<IRepository, RecordingSourceControl.Recorder>();
            var recorder = (RecordingSourceControl.Recorder)(object)proxy;
            recorder.Target = inner.Open(folder, author);
            recorder.Record = name =>
            {
                if (name == nameof(IRepository.UncommittedPaths))
                {
                    throw new SourceControlException("the folder is unreadable");
                }
            };
            return proxy;
        }

        public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

        public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;
    }

    [Fact]
    public async Task A_refused_proposal_spends_no_address_and_is_recorded_and_an_accepted_one_keeps_its_list()
    {
        using var desk = new DeskFixture();
        desk.Repo.Write("notes.md", "not committed");

        var refused = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(description: "As notes.md says", writes: "docs/a.md\ndocs/salon/salon.json"));

        Assert.True(refused.Refused);
        Assert.Contains("`docs/a.md` is outside", refused.Text);
        Assert.Contains("`docs/salon/salon.json` is protected", refused.Text);
        Assert.Contains("`notes.md`", refused.Text);
        var recorded = Assert.Single(desk.Log.OfType<ProposalRefused>());
        Assert.Equal("Fix it", recorded.Name);
        Assert.Equal(["docs/a.md"], recorded.Outside);
        Assert.Equal(["docs/salon/salon.json"], recorded.Protected);
        Assert.Equal(["notes.md"], recorded.Uncommitted);
        Assert.Empty(desk.State.Proposals);

        var accepted = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(writes: "src/fix.cs\ntests\\"));

        Assert.False(accepted.Refused, accepted.Text);
        Assert.Contains("proposal TST-PR-1", accepted.Text);
        Assert.Equal(["src/fix.cs", "tests/**"], Assert.Single(desk.State.Proposals).Asked.Writes);
    }

    [Theory]
    [InlineData("")]
    [InlineData("**")]
    [InlineData("../elsewhere/a.cs")]
    public async Task A_list_left_out_or_badly_given_is_refused_and_not_counted(string writes)
    {
        using var desk = new DeskFixture();

        var result = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(writes: writes));

        Assert.True(result.Refused);
        Assert.Empty(desk.State.Proposals);
        Assert.Empty(desk.Log.OfType<ProposalRefused>());
    }

    [Fact]
    public async Task A_call_without_the_list_is_told_how_to_give_it()
    {
        using var desk = new DeskFixture();

        var result = await desk.Result(Desk.ProposeTask, "Fix it", "Do the thing", "direct", "0", "");

        Assert.True(result.Refused);
        Assert.Contains("Give `writes`", result.Text);
    }

    [Fact]
    public async Task What_lies_out_of_reach_or_is_not_committed_is_mentioned()
    {
        using var desk = new DeskFixture();
        desk.Repo.Write("lib/old.cs", "x");
        desk.Repo.Commit("Add a file");
        desk.Repo.Write("src/new.cs", "x");

        var result = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(writes: "**/*.cs"));

        Assert.False(result.Refused, result.Text);
        Assert.Contains("`lib/old.cs`", result.Text);
        Assert.Contains("`src/new.cs`", result.Text);
        Assert.Contains("protected paths of the configuration were not checked", result.Text);
    }

    [Fact]
    public async Task Where_the_uncommitted_paths_cannot_be_read_the_proposal_goes_through_and_says_so()
    {
        using var desk = new DeskFixture();
        var room = TestEngine.DeskRoom(desk.Data, DeskFixture.Key, desk.Repo.Root, ["direct"], "model-a", sourceControl: new Unlisting(desk.Repo.Source));

        var result = await room.Tools(desk.Host).CallAsync(Desk.ProposeTask, DeskFixture.Propose(), CancellationToken.None);

        Assert.False(result.Refused, result.Text);
        Assert.Contains("not compared with the uncommitted paths", result.Text);
    }

    [Fact]
    public async Task Where_the_workflow_cannot_be_read_the_list_is_kept_and_said_to_be_unchecked()
    {
        using var desk = new DeskFixture();
        var room = TestEngine.DeskRoom(desk.Data, DeskFixture.Key, desk.Repo.Root, ["gone.json"], "model-a", sourceControl: desk.Repo.Source);

        var result = await room.Tools(desk.Host).CallAsync(Desk.ProposeTask, DeskFixture.Propose(workflow: "gone.json", writes: "anywhere/a.cs"), CancellationToken.None);

        Assert.False(result.Refused, result.Text);
        Assert.Contains("was not checked against what it can write", result.Text);
        Assert.Equal(["anywhere/a.cs"], Assert.Single(desk.State.Proposals).Asked.Writes);
    }

    [Fact]
    public void A_proposal_recorded_without_a_list_still_reads()
    {
        using var desk = new DeskFixture();
        desk.Host.Record(desk.Room.Settings, new TaskProposed { Id = "TST-PR-1", Name = "Old", Description = "d", Workflow = "direct" });

        Assert.Null(Assert.Single(desk.State.Proposals).Asked.Writes);
        Assert.DoesNotContain("\"writes\"", File.ReadAllText(Path.Combine(desk.ConversationFolder, ConversationHost.LogFile)));
    }
}
