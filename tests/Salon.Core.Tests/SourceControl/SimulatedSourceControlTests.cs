using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Core.Tests.SourceControl;

/// <summary>
/// The contract suite run against the simulation: first tier, no process, only memory and the temp folder.
/// A binding for another implementation inherits <see cref="SourceControlContractTests"/> the same way, with its own
/// <see cref="ISourceControlFixture"/> (and the <c>process</c> tier trait on the class).
/// </summary>
public sealed class SimulatedSourceControlTests : SourceControlContractTests
{
    protected override ISourceControlFixture CreateFixture() => new SimulatedFixture();

    /// <summary>A clock stopped at a time, in a zone of that time's offset.</summary>
    private sealed class StoppedAt(DateTimeOffset now) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("stopped", now.Offset, null, null);

        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
    }

    private sealed class SimulatedFixture : ISourceControlFixture
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-sc-contract", Guid.NewGuid().ToString("N"));
        private readonly SimulatedSourceControl _simulation = new();
        private int _count;

        public ISourceControl SourceControl => _simulation;

        public string FirstBranch => SimulatedSourceControl.FirstBranch;

        public string NewFolder(string name) => Path.Combine(_root, $"{name}-{++_count}");

        public string MakeRepository(IReadOnlyDictionary<string, string> files, Signature author) =>
            _simulation.AddRepository(NewFolder("repo"), files, author);

        public void ConfigureUserName(string repositoryFolder, string name) => _simulation.ConfigureUserName(repositoryFolder, name);

        public void ConfigurePerson(string repositoryFolder, Signature person) => _simulation.ConfigurePerson(repositoryFolder, person);

        public void Stage(string checkoutFolder, params string[] paths) => _simulation.Stage(checkoutFolder, paths);

        public void BeginMerge(string checkoutFolder, string commit) => _simulation.BeginMerge(checkoutFolder, commit);

        public string CommitByHand(string repositoryFolder, string parent, string message, Signature author, DateTimeOffset? at = null)
        {
            var clock = _simulation.Clock;
            _simulation.Clock = at is { } made ? new StoppedAt(made) : clock;
            try
            {
                return _simulation.MakeCommit(repositoryFolder, parent, new Dictionary<string, string?>(), message, author);
            }
            finally
            {
                _simulation.Clock = clock;
            }
        }

        public void LeaveUnderWay(string repositoryFolder) => _simulation.MarkUnderWay(repositoryFolder, "a merge is under way");

        public void Break(string repositoryFolder) => _simulation.Break(repositoryFolder);

        public IReadOnlyDictionary<string, string> PointingAt(string repositoryFolder) => new Dictionary<string, string>();

        // No command is started, so no environment changes the answer.
        public string AnswerIn(string folder, IReadOnlyDictionary<string, string> environment) => folder;

        public void Dispose()
        {
            _simulation.Dispose();
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, true);
            }
        }
    }
}
