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

    public static SpecialistSet Load(IRepository repository)
    {
        var head = repository.Head();
        var files = Json(SpecialistDefinition.Folder).Select(path => (path, repository.ReadFileAt(head, path))).ToList();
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
                config = SalonJson.ParseConfig(text.TrimStart('﻿'));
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
