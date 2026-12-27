using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Reads the repository's Specialists as committed in what the main checkout has checked out: the definitions, the
/// configuration and the workflows alike. Nothing uncommitted is read.
/// </summary>
public static class SpecialistLoader
{
    private const string WorkflowFolder = "docs/salon/workflows";

    public static SpecialistSet Load(IRepository repository) => Load(repository, repository.Head(), null);

    /// <summary>The same at a commit that was asked for already.</summary>
    internal static SpecialistSet Load(IRepository repository, string head) => Load(repository, head, null);

    /// <summary>
    /// Why the draft that <paramref name="tip"/> holds since <paramref name="from"/> may not be landed, or null. The
    /// definition is checked against the configuration, the workflows and the other definitions as the checkout has
    /// them now, not as they were when it was drafted.
    /// </summary>
    public static string? Landing(IRepository repository, string from, string tip)
    {
        return Refusal(repository, repository.PathsChanged(from, tip), path => repository.ReadFileAt(tip, path));
    }

    /// <summary>
    /// The check landing makes, on a draft that is not in a commit yet: <paramref name="changed"/> are the paths the
    /// draft changes since it began, and <paramref name="read"/> gives a file of the draft, or null where it has none.
    /// </summary>
    public static string? Refusal(IRepository repository, IReadOnlyList<string> changed, Func<string, string?> read)
    {
        if (SpecialistDrafting.Reaches(changed) is { } beyond)
        {
            return beyond;
        }

        if (SpecialistDrafting.Drafted(changed) is not [var path] || read(path) is not { } text)
        {
            return "A draft adds or changes exactly one definition file. This one does neither.";
        }

        var broken = Load(repository, repository.Head(), (path, text)).Broken.FirstOrDefault(b => b.Path == path);
        return broken is null ? null : $"The definition {path} cannot be landed: {string.Join(" ", broken.Problems)}";
    }

    private static SpecialistSet Load(IRepository repository, string head, (string Path, string? Text)? drafted)
    {
        SpecialistActivations.Counting.Value?.Invoke(SpecialistRead.Definitions);
        var files = Json(SpecialistDefinition.Folder).Where(path => path != drafted?.Path).Select(path => (path, repository.ReadFileAt(head, path))).ToList();
        if (drafted is { } draft)
        {
            files.Add((draft.Path, draft.Text));
        }

        if (files.Count == 0)
        {
            return new([], []);
        }

        SalonConfig? config = null;
        string? problem = null;
        if (repository.ReadFileAt(head, SalonConfig.RelativePath) is not { } text)
        {
            problem = $"{SalonConfig.RelativePath} is not committed.";
        }
        else
        {
            try
            {
                config = SalonJson.ParseConfig(text.TrimStart('﻿'), ConfigLoader.Registered);
            }
            catch (JsonException e)
            {
                problem = $"{SalonConfig.RelativePath} is not valid: {e.Message}";
            }
        }

        string[] workflows = [.. Templates.Names, .. Json(WorkflowFolder).Select(path => path[(WorkflowFolder.Length + 1)..]).Except(Templates.Names)];
        return Specialists.Resolve(files, config, problem, workflows);

        IEnumerable<string> Json(string folder) =>
            repository.ListFilesAt(head, folder).Where(path => path.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
    }
}
