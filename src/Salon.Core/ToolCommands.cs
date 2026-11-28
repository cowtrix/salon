namespace Salon.Core;

/// <summary>How one tool is carried out in this project.</summary>
public sealed record ToolCommand
{
    /// <summary>The command line. Null uses the check of the tool's name.</summary>
    public string? Command { get; init; }

    /// <summary>The command line when tests are selected. <c>{selection}</c> marks where the selection goes.</summary>
    public string? Selected { get; init; }

    /// <summary>What one selected name becomes. <c>{name}</c> marks the name.</summary>
    public string Each { get; init; } = ToolCommands.NamePlaceholder;

    /// <summary>What goes between selected names.</summary>
    public string Join { get; init; } = " ";

    /// <summary>What a call claims of the machine. Null uses the claims of the check of the tool's name.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, int>? Claims { get; init; }
}

public sealed record ToolsConfig
{
    public ToolCommand Build { get; init; } = new();
    public ToolCommand Test { get; init; } = new();
}

/// <summary>What a tool call comes to: a command line to run, or the reason it is refused.</summary>
public sealed record ToolPlan(string? CommandLine, string? Refusal);

/// <summary>Turns a call to one of salon's tools into the project's command line. The caller never supplies one.</summary>
public static class ToolCommands
{
    public const string Build = "build";
    public const string Test = "test";

    /// <summary>Asks for more about a call to <c>build</c> or <c>test</c>. It runs nothing.</summary>
    public const string Report = "report";
    public const string NamePlaceholder = "{name}";
    public const string SelectionPlaceholder = "{selection}";
    public const int LongestName = 200;
    public const int MostNames = 20;

    /// <summary>Nothing here means anything to cmd or sh once the selection is quoted.</summary>
    private const string TemplatePunctuation = " ._~=|&!(),-";

    /// <summary>The tools this project can carry out, in a fixed order.</summary>
    public static IReadOnlyList<string> Available(SalonConfig config)
    {
        var tools = new[] { Build, Test }.Where(tool => Command(config, tool) is not null).ToList();
        if (tools.Count > 0)
        {
            tools.Add(Report);
        }

        return tools;
    }

    /// <summary>
    /// False for a step whose work is documentation alone: an author that writes only under docs/, or a verifier
    /// of nothing but such authors. Nothing it writes can change what a build or a test run says.
    /// </summary>
    public static bool OfferedTo(Step step, Workflow workflow) => step.Kind switch
    {
        StepKind.Author => !Validator.IsDocumentationScope(step.WriteScope),
        StepKind.Verify => step.Verifies.Count == 0 || step.Verifies.Any(id =>
            workflow.Steps.FirstOrDefault(s => s.Id == id) is not { } author || !Validator.IsDocumentationScope(author.WriteScope)),
        _ => true,
    };

    public static ToolPlan Plan(SalonConfig config, string tool, IReadOnlyList<string> select, bool windowsShell)
    {
        if (tool is not (Build or Test) || Command(config, tool) is not { } command)
        {
            return Refuse($"There is no tool called '{Shown(tool)}'.");
        }

        if (select.Count == 0)
        {
            return new ToolPlan(command, null);
        }

        var settings = Settings(config, tool);
        if (tool != Test || settings.Selected is null)
        {
            return Refuse(tool == Test
                ? "This project has not configured test selection. Call test without select to run every test."
                : $"The {tool} tool takes no selection.");
        }

        if (select.Count > MostNames)
        {
            return Refuse($"At most {MostNames} names can be selected; {select.Count} were given.");
        }

        var bad = select.FirstOrDefault(name => !IsName(name));
        if (bad is not null)
        {
            return Refuse($"'{Shown(bad)}' is not a test name. A name is 1 to {LongestName} letters, digits, '.' and '_'.");
        }

        var selection = string.Join(settings.Join, select.Select(name => settings.Each.Replace(NamePlaceholder, name, StringComparison.Ordinal)));
        var quoted = windowsShell ? $"\"{selection}\"" : $"'{selection}'";
        return new ToolPlan(settings.Selected.Replace(SelectionPlaceholder, quoted, StringComparison.Ordinal), null);
    }

    /// <summary>
    /// What a call to the tool would claim of the machine: the tool's own claims, else those of the check of the
    /// same name, else nothing. It does not change what a call runs.
    /// </summary>
    public static IReadOnlyDictionary<string, int> Claims(SalonConfig config, string tool) =>
        tool is Build or Test
            ? Settings(config, tool).Claims ?? config.CheckClaims.GetValueOrDefault(tool) ?? NoClaims
            : NoClaims;

    private static readonly IReadOnlyDictionary<string, int> NoClaims = new Dictionary<string, int>();

    public static bool CanSelect(SalonConfig config) => config.Tools.Test.Selected is not null;

    /// <summary>What is wrong with the tool settings, or null.</summary>
    public static string? Problem(SalonConfig config)
    {
        foreach (var (tool, settings) in new[] { (Build, config.Tools.Build), (Test, config.Tools.Test) })
        {
            if (settings is null || settings.Each is null || settings.Join is null)
            {
                return $"tools.{tool} contains a null where a value is required.";
            }

            if (settings.Command is { } command && string.IsNullOrWhiteSpace(command))
            {
                return $"tools.{tool}.command is empty.";
            }

            if ($"{settings.Command}{settings.Selected}".Any(char.IsControl))
            {
                return $"tools.{tool} has a control character in a command.";
            }

            if (settings.Selected is { } selected && (tool != Test || Count(selected, SelectionPlaceholder) != 1))
            {
                return tool == Test
                    ? $"tools.test.selected must contain {SelectionPlaceholder} exactly once."
                    : "Only tools.test may have a selected command.";
            }

            // Salon quotes the selection itself. A quote of the project's own could close that one and let a name out.
            if (settings.Selected is not null && settings.Selected.IndexOfAny(['"', '\'', '`']) >= 0)
            {
                return "tools.test.selected may not contain a quote character. Salon quotes the selection itself.";
            }

            // An escape character of the shell's, hard against the placeholder, would undo the quote salon opens with.
            if (settings.Selected is { } standing && !StandsAlone(standing))
            {
                return $"tools.test.selected must have a space before {SelectionPlaceholder}, and a space or nothing after it.";
            }

            if (Count(settings.Each, NamePlaceholder) != 1)
            {
                return $"tools.{tool}.each must contain {NamePlaceholder} exactly once.";
            }

            var plain = settings.Each.Replace(NamePlaceholder, "", StringComparison.Ordinal) + settings.Join;
            if (plain.Any(c => !IsTemplateCharacter(c)))
            {
                var bad = plain.First(c => !IsTemplateCharacter(c));
                var shown = char.IsControl(bad) ? $"U+{(int)bad:X4}" : bad.ToString();
                return $"tools.{tool}: '{shown}' may not be used in each or join. Letters, digits, space and {TemplatePunctuation.Trim()} may.";
            }
        }

        return null;
    }

    private static bool StandsAlone(string selected)
    {
        var at = selected.IndexOf(SelectionPlaceholder, StringComparison.Ordinal);
        var end = at + SelectionPlaceholder.Length;
        return at > 0 && selected[at - 1] == ' ' && (end == selected.Length || selected[end] == ' ');
    }

    private static ToolCommand Settings(SalonConfig config, string tool) => tool == Build ? config.Tools.Build : config.Tools.Test;

    private static string? Command(SalonConfig config, string tool) =>
        Settings(config, tool).Command ?? config.Checks.GetValueOrDefault(tool);

    private static ToolPlan Refuse(string reason) => new(null, reason);

    private static bool IsName(string? name) =>
        name is { Length: > 0 and <= LongestName } && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_');

    private static bool IsTemplateCharacter(char c) => char.IsAsciiLetterOrDigit(c) || TemplatePunctuation.Contains(c);

    private static string Shown(string? name) => name is null ? "" : name.Length <= 40 ? name : name[..40] + "…";

    private static int Count(string text, string part) => text.Split(part).Length - 1;
}
