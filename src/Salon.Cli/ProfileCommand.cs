using System.Globalization;
using System.Text.Json;
using Salon.Core;
using Salon.Engine;

namespace Salon.Cli;

/// <summary>
/// `salon profile preview`: a workflow as ordinary selection gives it beside the same workflow under a profile. It reads
/// the trial file, the workflow and salon.json, and writes nothing.
/// </summary>
/// <remarks>What the files hold is never echoed where they cannot be read, as a fault's own message can quote them.</remarks>
internal sealed class ProfileCommand(string working, Func<string> repositoryRoot, TextWriter output, TextWriter error)
{
    /// <summary>The trial's file and the profile; null where the options are not understood, which <paramref name="refusal"/> then says.</summary>
    public static (string? File, string Profile)? Options(string[] options, out string? refusal)
    {
        refusal = null;
        string? file = null, profile = null;
        for (var i = 0; i < options.Length; i += 2)
        {
            var option = options[i];
            if (option is not ("--file" or "--profile"))
            {
                refusal = $"profile preview has no option '{option}'. It takes --file <trial.json> and --profile <name>, together.";
            }
            else if (i + 1 >= options.Length || options[i + 1].Length == 0)
            {
                refusal = $"{option} takes a value.";
            }
            else if ((option == "--file" ? file : profile) is not null)
            {
                refusal = $"{option} is given more than once.";
            }

            if (refusal is not null)
            {
                return null;
            }

            if (option == "--file")
            {
                file = options[i + 1];
            }
            else
            {
                profile = options[i + 1];
            }
        }

        if ((file is null) != (profile is null))
        {
            refusal = "--file and --profile go together: give both, or neither.";
            return null;
        }

        return (file, profile ?? ProfileDeclaration.DefaultId);
    }

    public int Run(string named, string? file, string profile)
    {
        TrialDocument? document = null;
        if (file is not null)
        {
            var reading = TrialFile.Read(Full(file));
            if (reading.Diagnostic is { } diagnostic)
            {
                return Fail(Program.Invalid, diagnostic.ToString());
            }

            document = reading.Document;
        }

        var source = Templates.Names.Contains(named) ? named : Full(named);
        var resolved = ProfileResolver.Resolve(profile, document);
        if (resolved.Refusal is { } unresolved)
        {
            return Unresolved(source, profile, unresolved);
        }

        var root = repositoryRoot();
        Workflow workflow;
        try
        {
            workflow = Templates.Resolve(source);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return Fail(Program.Invalid, $"'{source}' is no built-in workflow, and there is no such file.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Fail(Program.Invalid, $"'{source}' could not be read.");
        }
        catch (Exception e)
        {
            return Fail(Program.Invalid, $"'{source}' is not a valid workflow document{Place(e)}.");
        }

        var path = Path.Combine(root, SalonConfig.RelativePath);
        if (!File.Exists(path))
        {
            return Fail(Program.SetupFailed, $"{SalonConfig.RelativePath} was not found in {root}.");
        }

        SalonConfig config;
        try
        {
            config = SalonJson.ParseConfig(File.ReadAllText(path), ConfigLoader.Registered);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Fail(Program.SetupFailed, $"{path} could not be read.");
        }
        catch (Exception e)
        {
            return Fail(Program.SetupFailed, $"{path} is not valid{Place(e)}.");
        }

        if (config.NoProvider() is { } noProvider)
        {
            return Fail(Program.SetupFailed, noProvider);
        }

        var comparison = ProfilePreview.Compare(workflow, source, config, resolved.Resolution!);
        if (comparison.Failure is { } failure)
        {
            return Refused(comparison, failure, profile, path);
        }

        // Only a plugin's choice is a difference the person asked for.
        if (comparison.Differences.Any(d => d.Plugin is null || d.Kind == DifferenceKind.Definition))
        {
            Say(error, "The two sides disagree where no profile's plugin asks for a change, so neither is to be relied on.");
            Sources(error, comparison, path);
            foreach (var difference in comparison.Differences)
            {
                Say(error, $"  differs: {(difference.Step is { } step ? $"step '{step}'" : "the workflow")}");
            }

            return Program.SetupFailed;
        }

        Shown(comparison, profile, file is not null);
        return Program.Ok;
    }

    private void Shown(ProfileComparison comparison, string profile, bool trial)
    {
        var ordinary = comparison.Ordinary;
        Say(output, $"Workflow '{ordinary.Id}', from {Origin(ordinary.Source)}");
        Say(output, $"Profile '{profile}'");
        Say(output);
        Say(output, "Steps:");
        foreach (var step in ordinary.Steps)
        {
            var kind = step.Kind switch
            {
                StepKind.Author => "author",
                StepKind.Verify => $"review of {Listed(step.Judges)}",
                StepKind.Check => "check",
                _ => "gate",
            };
            Say(output, $"  {step.Id} ({kind}){(step.Model is { } model ? $": {Model(model)}, {Chosen(model.Origin)}" : "")}");
            if (comparison.Differences.FirstOrDefault(d => d.Step == step.Id) is { New: { } proposed, Plugin: { } plugin })
            {
                Say(output, $"    proposed: {Model(proposed)}, supplied by plugin '{plugin}'");
            }
        }

        Say(output);
        var changed = comparison.Differences.Count;
        Say(output, comparison.Agrees
            ? "The two sides agree."
            : $"The two sides differ at {changed} step{(changed == 1 ? "" : "s")}.");
        Changes(output, comparison);
        if (trial && changed > 0)
        {
            Say(output);
            Say(output, "Weights describe relative charges. How many tokens a step uses is unknown. No extra turn or access is requested.");
        }

        Say(output);
        Say(output, "Unchanged:");
        foreach (var step in ordinary.Steps)
        {
            if (step.Checks.Count > 0)
            {
                Say(output, $"  checks: {step.Id} runs {Listed(step.Checks)}");
            }

            if (step.WriteScope.Count > 0)
            {
                Say(output, $"  write scope: {step.Id} writes {Listed(step.WriteScope)}");
            }

            if (step.Rights.Count > 0)
            {
                var rights = step.Rights.Select(r => r.Any ? $"{r.Name} (any host)" : r.Hosts.Count > 0 ? $"{r.Name} (hosts: {Listed(r.Hosts)})" : r.Name);
                Say(output, $"  rights: {step.Id} holds {string.Join(", ", rights)}");
            }

            if (step.Kind == StepKind.HumanGate)
            {
                Say(output, $"  gate: {step.Id} goes to {step.GoesTo}");
            }
        }

        if (ordinary.Steps.All(s => s.Rights.Count == 0))
        {
            Say(output, "  rights: no step holds an extra one");
        }

        Say(output);
        Sources(output, comparison, null);
    }

    /// <summary>Each difference with the author it judges and the way from the profile to its supplier.</summary>
    private static void Changes(TextWriter to, ProfileComparison comparison)
    {
        foreach (var difference in comparison.Differences)
        {
            if (difference.Step is not { } step || difference.Plugin is not { } plugin)
            {
                continue;
            }

            Say(to);
            Say(to, difference.Kind == DifferenceKind.Source
                ? $"Step '{step}': a change of source only, with the same provider, model and weight"
                : $"Step '{step}': changed model");
            foreach (var judged in difference.Judges)
            {
                Say(to, $"  judges '{judged.Step}'{(judged.Model is { } author ? $", on {Model(author)}" : "")}");
            }

            Say(to, $"  old: {(difference.Old is { } old ? Model(old) : "no model")}");
            Say(to, $"  new: {(difference.New is { } now ? Model(now) : "no model")}");
            Say(to, $"  chain: {Chain(comparison.Resolution, plugin)}");
        }
    }

    private int Refused(ProfileComparison comparison, ComparisonFailure failure, string profile, string configuration)
    {
        if (failure.Side == ComparisonSide.Ordinary)
        {
            Say(error, "The ordinary side is refused: the workflow is refused as it stands today, without any profile.");
            Say(error, $"  {failure.Message}");
        }
        else
        {
            Say(error, $"The proposed side is refused: the workflow under profile '{profile}' would not start.");
            Say(error, $"  {failure.Message}");
            foreach (var shared in failure.Shared)
            {
                Say(error, $"  Review '{shared.Review}' would run on the model of '{shared.Author}', the author it judges. "
                    + $"Plugin '{shared.Plugin}' supplies that model, and no review may share its author's.");
                Say(error, $"  chain: {Chain(comparison.Resolution, shared.Plugin)}");
            }

            foreach (var refused in failure.Choices)
            {
                Say(error, $"  chain: {Chain(comparison.Resolution, refused.Choice.Plugin)}");
            }

            Changes(error, comparison);
        }

        Say(error);
        Sources(error, comparison, configuration);
        return Program.SetupFailed;
    }

    private int Unresolved(string source, string profile, ProfileRefusal refusal)
    {
        Say(error, $"Profile '{profile}' is refused, so there is no proposed side.");
        // The resolver keeps each name on its own line.
        foreach (var line in refusal.Message.Split('\n'))
        {
            Say(error, line);
        }

        if (refusal.Kind == ProfileRefusalKind.Conflict)
        {
            Say(error, "Selecting a profile that enables only one of them resolves the conflict.");
        }

        Say(error);
        Say(error, "Sources:");
        Say(error, $"  workflow: {Origin(source)}");
        foreach (var declared in refusal.Sources)
        {
            Say(error, $"  {new DeclarationName(declared.Kind, declared.Id)} from {declared.File}");
        }

        return Program.SetupFailed;
    }

    /// <summary>The workflow, the configuration where <paramref name="configuration"/> names it, and each declaration.</summary>
    private static void Sources(TextWriter to, ProfileComparison comparison, string? configuration)
    {
        Say(to, "Sources:");
        Say(to, $"  workflow: {Origin(comparison.Ordinary.Source)}");
        if (configuration is not null)
        {
            Say(to, $"  configuration: {configuration}");
        }

        foreach (var declared in comparison.Resolution.Lineage.Concat(comparison.Resolution.Plugins))
        {
            var name = new DeclarationName(declared.Source.Kind, declared.Source.Id);
            Say(to, $"  {name} from {declared.Source.File}, revision {declared.Revision}, sha256 {declared.Digest}");
        }
    }

    private static string Origin(string source) => Templates.Names.Contains(source) ? $"the built-in '{source}'" : source;

    private static string Chain(ProfileResolution resolution, string plugin) => string.Join(" -> ", resolution.ChainTo(plugin));

    private static string Model(DescribedModel model) =>
        model.Choice is { } choice
            ? $"model '{model.Name}' (provider '{choice.Provider}', id '{choice.Id}', weight {choice.Weight.ToString(CultureInfo.InvariantCulture)}{(choice.Effort is null ? "" : $", effort '{choice.Effort}'")})"
            : $"model '{model.Name}', which salon.json does not map";

    private static string Chosen(ModelOrigin origin) => origin switch
    {
        ModelOrigin.StepModels => "chosen by the workflow's step models",
        ModelOrigin.RoleDefault => "chosen by the repository's role default",
        _ => "chosen by the step",
    };

    private static string Listed(IReadOnlyList<string> items) => string.Join(", ", items);

    /// <summary>Where a fault is, without the fault's message, which may quote the file.</summary>
    private static string Place(Exception e) => e switch
    {
        JsonException { Path: { } path } => $" at {path}",
        JsonException { LineNumber: { } line, BytePositionInLine: var position } => $" at line {line + 1}, byte {position + 1}",
        _ => "",
    };

    private string Full(string path) => Path.GetFullPath(path, working);

    /// <summary>One line, whatever the files' names hold.</summary>
    private static void Say(TextWriter to, string text = "") => to.WriteLine(ProfileComparison.Printable(text));

    private int Fail(int code, string message)
    {
        Say(error, message);
        return code;
    }
}
