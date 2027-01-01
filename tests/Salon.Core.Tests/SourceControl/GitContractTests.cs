namespace Salon.Core.Tests.SourceControl;

// The contract suite run against the git implementation, on real throwaway repositories: starts git, so the process tier.

[Trait("Tier", "process")]
public sealed class GitRepositoryContractTests : RepositoryContractTests
{
    protected override ISourceControlFixture CreateFixture() => new GitSourceControlFixture();
}

[Trait("Tier", "process")]
public sealed class GitCommitContractTests : CommitContractTests
{
    protected override ISourceControlFixture CreateFixture() => new GitSourceControlFixture();
}

[Trait("Tier", "process")]
public sealed class GitContentContractTests : ContentContractTests
{
    protected override ISourceControlFixture CreateFixture() => new GitSourceControlFixture();
}

[Trait("Tier", "process")]
public sealed class GitMergeContractTests : MergeContractTests
{
    protected override ISourceControlFixture CreateFixture() => new GitSourceControlFixture();
}

[Trait("Tier", "process")]
public sealed class GitWorkingCopyContractTests : WorkingCopyContractTests
{
    protected override ISourceControlFixture CreateFixture() => new GitSourceControlFixture();
}
