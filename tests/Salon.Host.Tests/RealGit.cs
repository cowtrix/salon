using Salon.SourceControl;

namespace Salon.Host.Tests;

/// <summary>The source control of the tests here that run on real repositories.</summary>
internal static class RealGit
{
    public static ISourceControl Source { get; } = new GitSourceControl();
}
