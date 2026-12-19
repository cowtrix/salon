using Salon.Core;

namespace Salon.Engine;

/// <summary>What a resolved profile would change in what starting a task selects, found without starting one.</summary>
public static class ProfilePreview
{
    /// <inheritdoc cref="OrdinarySelection.Describe"/>
    public static ProfileComparison Compare(Workflow workflow, string source, SalonConfig config, ProfileResolution resolution)
    {
        var ordinary = OrdinarySelection.Describe(workflow, source, config);
        if (ProfileComparison.WithoutCandidate(resolution, workflow, ordinary) is { } ended)
        {
            return ended;
        }

        var candidate = ProfileComparison.Apply(workflow, resolution.Choices);
        return ProfileComparison.Of(resolution, workflow, ordinary, candidate, OrdinarySelection.Describe(candidate, source, config));
    }
}
