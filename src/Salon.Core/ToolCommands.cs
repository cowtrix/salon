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

    /// <summary>A filter every selection of tests is put inside, where <c>{selection}</c> marks it. Null filters nothing.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Within { get; init; }

    /// <summary>
    /// The command line that lists the tests a selection matches, where <c>{selection}</c> marks it as in <see cref="Selected"/>.
    /// Null counts nothing.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Listing { get; init; }

    /// <summary>The line that opens a list of tests in the output of <see cref="Listing"/>, each test an indented line beneath it. Null is <see cref="ToolCommands.DefaultListed"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Listed { get; init; }

    /// <summary>The most tests one call with a selection may run. Null sets no limit. It needs <see cref="Listing"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? Limit { get; init; }

    /// <summary>What a call claims of the machine. Null uses the claims of the check of the tool's name.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, int>? Claims { get; init; }
}

/// <summary>How a page of the project is served for <c>look</c>.</summary>
public sealed record LookTool
{
    public const int DefaultSettle = 4;

    /// <summary>The command line that serves the page until it is stopped. <c>{port}</c> marks the port, <c>{view}</c> the name the caller gives.</summary>
    public string Serve { get; init; } = "";

    /// <summary>Environment variables of the command. <c>{home}</c> in a value is an empty folder made for the call.</summary>
    public IReadOnlyDictionary<string, string> Env { get; init; } = new Dictionary<string, string>();

    /// <summary>Seconds a page is given after it loads before its picture is taken.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? Settle { get; init; }

    /// <summary>The browser's executable. Null looks for one installed on the machine.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Browser { get; init; }

    /// <summary>What a call claims of the machine.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, int>? Claims { get; init; }
}

public sealed record ToolsConfig
{
    public ToolCommand Build { get; init; } = new();
    public ToolCommand Test { get; init; } = new();

    /// <summary>Null when the project serves no page to look at.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public LookTool? Look { get; init; }
}

/// <summary>One call to <c>look</c>, ready to be carried out but for the port and the folder.</summary>
/// <param name="Serve">The command line, with <c>{port}</c> still in it.</param>
/// <param name="Env">The environment, with <c>{home}</c> still in its values.</param>
public sealed record LookRequest(
    string Serve,
    IReadOnlyDictionary<string, string> Env,
    IReadOnlyList<string> Paths,
    int Width,
    int Height,
    bool Dark,
    int Settle,
    string? Browser)
{
    /// <summary>What is done on each path once it has loaded and settled, in order. Empty takes one picture of it.</summary>
    public IReadOnlyList<LookStep> Steps { get; init; } = [];

    /// <summary>What the answer says of a size that was given outside its range. Null where each was taken as given.</summary>
    public string? Resized { get; init; }
}

/// <summary>What a call to <c>look</c> comes to: a request, or the reason it is refused.</summary>
public sealed record LookPlan(LookRequest? Request, string? Refusal);

/// <summary>What a tool call comes to: a command line to run, or the reason it is refused.</summary>
/// <param name="Listing">The command line that lists the tests the call would run, where the project limits them; else null.</param>
/// <param name="Limit">The most tests the call may run, with <paramref name="Listing"/>.</param>
public sealed record ToolPlan(string? CommandLine, string? Refusal, string? Listing = null, int? Limit = null);

/// <summary>Turns a call to one of salon's tools into the project's command line. The caller never supplies one.</summary>
public static class ToolCommands
{
    public const string ListFiles = "list_files";
    public const string ReadFile = "read_file";
    public const string SearchFiles = "search_files";
    public const string EditFile = "edit_file";
    public static IReadOnlyList<string> FileReaders { get; } = [ListFiles, ReadFile, SearchFiles];

    public const string Build = "build";
    public const string Test = "test";

    /// <summary>Runs the command of one of the checks <see cref="Runnable"/> names.</summary>
    public const string RunCheck = "run_check";

    /// <summary>Asks for more about a call to <c>build</c>, <c>test</c> or <c>run_check</c>. It runs nothing.</summary>
    public const string Report = "report";

    /// <summary>Takes pictures of pages the project serves.</summary>
    public const string Look = "look";
    public const string PortPlaceholder = "{port}";
    public const string ViewPlaceholder = "{view}";
    public const string HomePlaceholder = "{home}";
    public const int MostPaths = 6;
    public const int LongestPath = 500;
    public const int DefaultWidth = 1440;
    public const int DefaultHeight = 900;
    public const int MostSteps = 20;
    public const int MostPictures = 12;
    public const int LongestWait = 10000;
    public const int MostPresses = 100;

    /// <summary>Opens the string that carries the steps of a call to <c>look</c>, as JSON, after its paths. No path begins so.</summary>
    public const string StepsPrefix = "steps:";
    public const string NamePlaceholder = "{name}";
    public const string SelectionPlaceholder = "{selection}";

    /// <summary>Stands among the names of a call to <c>test</c> that leaves the project's <c>within</c> out. No name has a ':'.</summary>
    public const string EveryTier = "everyTier:true";
    public const int LongestName = 200;
    public const int MostNames = 60;

    /// <summary>A Windows command line holds 8191 characters, and the shell's own words are part of it.</summary>
    public const int LongestCommandLine = 8000;

    /// <summary>Nothing here means anything to cmd or sh once the selection is quoted.</summary>
    private const string TemplatePunctuation = " ._~=|&!(),-";

    /// <summary>
    /// The checks <see cref="RunCheck"/> may run in a task of the workflow: those its check steps name, but for
    /// <c>build</c> and <c>test</c>, which have tools of their own, checks for landings only and salon's check of the plans.
    /// </summary>
    public static IReadOnlyList<string> Runnable(SalonConfig config, Workflow workflow) =>
        [.. Named(workflow).Where(name => config.Checks.ContainsKey(name) && !config.LandingOnly.Contains(name))];

    /// <summary>As <see cref="Runnable"/>, before the configuration is read.</summary>
    internal static IEnumerable<string> Named(Workflow workflow) =>
        workflow.Steps.Where(step => step.Kind == StepKind.Check).SelectMany(step => step.Checks)
            .Where(name => name is not (Build or Test or Plans.CheckName))
            .Distinct(StringComparer.Ordinal);

    /// <summary>A call to <c>run_check</c>: the check's own command, or the reason it is refused.</summary>
    /// <param name="runnable">The checks the call may name: <see cref="Runnable"/>.</param>
    public static ToolPlan Running(SalonConfig config, IReadOnlyList<string> runnable, string check) =>
        runnable.Contains(check, StringComparer.Ordinal)
            ? new ToolPlan(config.Checks[check], null)
            : Refuse($"'{Shown(check)}' is not a check that {RunCheck} runs. It takes: {string.Join(", ", runnable.Select(name => $"`{name}`"))}.");

    /// <summary>The check whose reader reads what a call printed; null where the call is of no check.</summary>
    public static string? CheckOf(string tool, IReadOnlyList<string> select) =>
        tool is Build or Test ? tool : tool == RunCheck ? select.FirstOrDefault() : null;

    /// <summary>The tools this project can carry out, in a fixed order.</summary>
    /// <param name="runsChecks">Whether there is a check for <see cref="RunCheck"/> to run.</param>
    public static IReadOnlyList<string> Available(SalonConfig config, bool runsChecks = false)
    {
        var tools = new[] { Build, Test }.Where(tool => Command(config, tool) is not null).ToList();
        if (runsChecks)
        {
            tools.Add(RunCheck);
        }

        if (tools.Count > 0)
        {
            tools.Add(Report);
        }

        if (config.Tools.Look is not null)
        {
            tools.Add(Look);
        }

        return tools;
    }

    /// <summary>
    /// A call to <c>look</c>, as the tool server hands it over: the view, "true" for dark, the width and the height,
    /// each empty where not given, then the paths, and last, where steps are given, <see cref="StepsPrefix"/> and the steps.
    /// </summary>
    public static LookPlan Looking(SalonConfig config, IReadOnlyList<string> given)
    {
        static LookPlan No(string reason) => new(null, reason);

        if (config.Tools.Look is not { } look)
        {
            return No("This project serves no page to look at.");
        }

        var (view, paths) = ViewAndPaths(given);
        var dark = string.Equals((given.ElementAtOrDefault(1) ?? "").Trim(), "true", StringComparison.OrdinalIgnoreCase);
        var hasView = look.Serve.Contains(ViewPlaceholder, StringComparison.Ordinal);
        if (hasView && !IsViewName(view))
        {
            return No(view.Length == 0
                ? "Give a view: the name of what the project is to serve."
                : $"'{Shown(view)}' is not a view. A view is 1 to 60 letters, digits, '.', '_' and '-'.");
        }

        if (!hasView && view.Length > 0)
        {
            return No("This project's page takes no view. Leave it out.");
        }

        if (Size("width", given.ElementAtOrDefault(2), DefaultWidth, 320, 3840) is not var (width, narrowed))
        {
            return No("The width is a whole number from 320 to 3840.");
        }

        if (Size("height", given.ElementAtOrDefault(3), DefaultHeight, 240, 2160) is not var (height, shortened))
        {
            return No("The height is a whole number from 240 to 2160.");
        }

        if (paths.Count is 0 or > MostPaths)
        {
            return No($"Give 1 to {MostPaths} paths; {paths.Count} were given.");
        }

        if (paths.FirstOrDefault(p => !IsPath(p)) is { } bad)
        {
            return No($"'{Shown(bad)}' is not a path. A path begins with one '/', has no space or backslash, and is at most {LongestPath} characters.");
        }

        IReadOnlyList<LookStep> steps = [];
        if (StepsGiven(given) is { } json)
        {
            (steps, var refusal) = LookSteps.Read(json);
            if (refusal is not null)
            {
                return No(refusal);
            }
        }

        // Where the last step is not a picture, one more is taken after it.
        var pictures = paths.Count * (steps.Count(s => s.Do == LookStep.Picture) + (steps.LastOrDefault()?.Do == LookStep.Picture ? 0 : 1));
        if (pictures > MostPictures)
        {
            return No($"A call gives at most {MostPictures} pictures; these steps on {paths.Count} path{(paths.Count == 1 ? "" : "s")} would give {pictures}.");
        }

        var resized = string.Join('\n', new[] { narrowed, shortened }.OfType<string>());
        return new LookPlan(
            new LookRequest(look.Serve.Replace(ViewPlaceholder, view, StringComparison.Ordinal), look.Env, paths, width, height, dark, look.Settle ?? LookTool.DefaultSettle, look.Browser)
            {
                Steps = steps,
                Resized = resized.Length > 0 ? resized : null,
            },
            null);
    }

    /// <summary>The view and the paths of a call to <c>look</c>, as <see cref="Looking"/> is handed it.</summary>
    public static (string View, IReadOnlyList<string> Paths) ViewAndPaths(IReadOnlyList<string> given) =>
        ((given.ElementAtOrDefault(0) ?? "").Trim(), given.Skip(4).SkipLast(StepsGiven(given) is null ? 0 : 1).Select(p => (p ?? "").Trim()).ToList());

    private static string? StepsGiven(IReadOnlyList<string> given) =>
        given.Count > 4 && given[^1] is { } last && last.StartsWith(StepsPrefix, StringComparison.Ordinal) ? last[StepsPrefix.Length..] : null;

    /// <summary>A size of the window, a number outside its range taken as the nearest bound. Null where what is given is no whole number.</summary>
    private static (int Size, string? Said)? Size(string name, string? text, int otherwise, int least, int most)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return (otherwise, null);
        }

        if (!long.TryParse(text.Trim(), System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out var given))
        {
            return null;
        }

        var size = (int)Math.Clamp(given, least, most);
        return (size, size == given ? null : $"The {name} {given} is outside {least} to {most}: {size} was used.");
    }

    private static bool IsViewName(string view) =>
        view is { Length: > 0 and <= 60 } && view.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');

    private static bool IsPath(string path) =>
        path is { Length: > 0 and <= LongestPath } && path[0] == '/' && !path.StartsWith("//", StringComparison.Ordinal)
        && !path.Any(c => char.IsControl(c) || char.IsWhiteSpace(c) || c == '\\');

    private static string? LookProblem(LookTool look)
    {
        if (look.Serve is null || look.Env is null || look.Env.Any(e => e.Value is null))
        {
            return "tools.look contains a null where a value is required.";
        }

        if (string.IsNullOrWhiteSpace(look.Serve) || !look.Serve.Contains(PortPlaceholder, StringComparison.Ordinal))
        {
            return $"tools.look.serve must be a command line containing {PortPlaceholder}.";
        }

        if ($"{look.Serve}{look.Browser}{string.Concat(look.Env.Keys)}{string.Concat(look.Env.Values)}".Any(char.IsControl))
        {
            return "tools.look has a control character.";
        }

        if (look.Env.Keys.FirstOrDefault(k => k.Length == 0 || !k.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')) is { } key)
        {
            return $"tools.look.env names '{Shown(key)}', which is not the name of a variable.";
        }

        if (look.Settle is < 0 or > 60)
        {
            return "tools.look.settle is a number of seconds from 0 to 60.";
        }

        return look.Browser is { } browser && string.IsNullOrWhiteSpace(browser) ? "tools.look.browser is empty." : null;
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

        var settings = Settings(config, tool);
        var (names, everyTier) = Selection(select);
        if (names.Count == 0)
        {
            // The whole command has a filter of its own, which everyTier does not reach.
            if (everyTier && settings.Within is not null)
            {
                return Refuse("everyTier applies to a selection. Give select with it, or leave it out.");
            }

            return tool == Test && settings.Selected is not null
                ? Refuse("Give select. A call without names runs the whole suite, which the workflow's check runs after your step. Name the tests you added and those your change may have broken.")
                : new ToolPlan(command, null);
        }

        if (tool != Test || settings.Selected is null)
        {
            return Refuse(tool == Test
                ? "This project has not configured test selection. Call test without select to run every test."
                : $"The {tool} tool takes no selection.");
        }

        if (names.Count > MostNames)
        {
            return Refuse($"At most {MostNames} names can be selected; {names.Count} were given.");
        }

        var bad = names.FirstOrDefault(name => !IsName(name));
        if (bad is not null)
        {
            return Refuse($"'{Shown(bad)}' is not a test name. A name is 1 to {LongestName} letters, digits, '.' and '_'.");
        }

        var selection = string.Join(settings.Join, names.Select(name => settings.Each.Replace(NamePlaceholder, name, StringComparison.Ordinal)));
        if (!everyTier)
        {
            selection = Within(settings, selection);
        }

        var quoted = windowsShell ? $"\"{selection}\"" : $"'{selection}'";
        var line = settings.Selected.Replace(SelectionPlaceholder, quoted, StringComparison.Ordinal);
        var listing = settings is { Limit: not null, Listing: { } list } ? list.Replace(SelectionPlaceholder, quoted, StringComparison.Ordinal) : null;
        return Math.Max(line.Length, listing?.Length ?? 0) is var longest && longest > LongestCommandLine
            ? Refuse($"The selection makes a command line of {longest} characters, and at most {LongestCommandLine} can be run. Select fewer names, or whole classes.")
            : new ToolPlan(line, null, listing, listing is null ? null : settings.Limit);
    }

    /// <summary>The line under which a listing of tests is read when <see cref="ToolCommand.Listed"/> is not set. It is what <c>dotnet test --list-tests</c> prints.</summary>
    public const string DefaultListed = "The following Tests are available:";

    /// <summary>
    /// How many tests the output of a listing command names: the indented lines beneath each line that opens a list,
    /// one for each line. Null where no list is opened, as where the build failed or nothing matched.
    /// </summary>
    public static int? Counted(SalonConfig config, string output)
    {
        var opening = (config.Tools.Test.Listed ?? DefaultListed).Trim();
        int? count = null;
        var inList = false;
        foreach (var line in output.ReplaceLineEndings("\n").Split('\n'))
        {
            if (line.Trim() == opening)
            {
                inList = true;
                count ??= 0;
            }
            else if (inList && line.Length > 0 && char.IsWhiteSpace(line[0]) && line.Trim().Length > 0)
            {
                count++;
            }
            else
            {
                inList = false;
            }
        }

        return count;
    }

    /// <summary>The refusal of a call that would run more tests than the project's limit, else null.</summary>
    public static string? OverLimit(int count, int limit) =>
        count > limit
            ? $"This selection matches {count} tests, and one call may run at most {limit}. A name matches by part: give longer names, or names of single classes. Name the tests you added and those your change may have broken; the workflow's check runs the rest."
            : null;

    /// <summary>The names a call to <c>test</c> selects, and whether it leaves <c>within</c> out.</summary>
    public static (IReadOnlyList<string> Names, bool EveryTier) Selection(IReadOnlyList<string> select) =>
        ([.. select.Where(name => name != EveryTier)], select.Contains(EveryTier));

    /// <summary>The note on the answer to a call whose selection was run inside <c>within</c>, else null.</summary>
    public static string? Filtered(SalonConfig config, string tool, IReadOnlyList<string> select)
    {
        var (names, everyTier) = Selection(select);
        return tool == Test && names.Count > 0 && !everyTier && config.Tools.Test.Within is { } within
            ? $"The selection ran only what also matches the project's filter, `{within}`. A selected test that the filter leaves out did not run: it has not passed. Give everyTier as true to run the selection without the filter."
            : null;
    }

    private static string Within(ToolCommand settings, string selection) =>
        settings.Within?.Replace(SelectionPlaceholder, selection, StringComparison.Ordinal) ?? selection;

    /// <summary>
    /// What a call to the tool would claim of the machine: the tool's own claims, else those of the check of the
    /// same name, else nothing. It does not change what a call runs.
    /// </summary>
    public static IReadOnlyDictionary<string, int> Claims(SalonConfig config, string tool) => DeclaredClaims(config, tool) ?? NoClaims;

    /// <summary>
    /// As <see cref="Claims"/>, but null where a command's claim is not declared and so is to be estimated. A tool
    /// that runs no command of the repository's declares that it claims nothing.
    /// </summary>
    public static IReadOnlyDictionary<string, int>? DeclaredClaims(SalonConfig config, string tool) =>
        tool is Build or Test
            ? Settings(config, tool).Claims ?? config.CheckClaims.GetValueOrDefault(tool)
            : tool == Look ? config.Tools.Look?.Claims
            : NoClaims;

    private static readonly IReadOnlyDictionary<string, int> NoClaims = new Dictionary<string, int>();

    public static bool CanSelect(SalonConfig config) => config.Tools.Test.Selected is not null;

    /// <summary>What is wrong with the tool settings, or null.</summary>
    public static string? Problem(SalonConfig config)
    {
        if (config.Tools.Look is { } look && LookProblem(look) is { } problem)
        {
            return problem;
        }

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

            if (settings.Listing is not null || settings.Limit is not null || settings.Listed is not null)
            {
                if (LimitProblem(tool, settings) is { } limiting)
                {
                    return limiting;
                }
            }

            if (Count(settings.Each, NamePlaceholder) != 1)
            {
                return $"tools.{tool}.each must contain {NamePlaceholder} exactly once.";
            }

            if (settings.Within is { } within && (tool != Test || Count(within, SelectionPlaceholder) != 1))
            {
                return tool == Test
                    ? $"tools.test.within must contain {SelectionPlaceholder} exactly once."
                    : "Only tools.test may have a within.";
            }

            var plain = settings.Each.Replace(NamePlaceholder, "", StringComparison.Ordinal) + settings.Join
                + settings.Within?.Replace(SelectionPlaceholder, "", StringComparison.Ordinal);
            if (plain.Any(c => !IsTemplateCharacter(c)))
            {
                var bad = plain.First(c => !IsTemplateCharacter(c));
                var shown = char.IsControl(bad) ? $"U+{(int)bad:X4}" : bad.ToString();
                return $"tools.{tool}: '{shown}' may not be used in each, join or within. Letters, digits, space and {TemplatePunctuation.Trim()} may.";
            }
        }

        return null;
    }

    private static string? LimitProblem(string tool, ToolCommand settings)
    {
        if (tool != Test)
        {
            return "Only tools.test may have a listing, a listed or a limit.";
        }

        if (settings.Limit is < 1)
        {
            return "tools.test.limit is a number of tests from 1.";
        }

        if (settings.Limit is not null && settings.Listing is null)
        {
            return "tools.test.limit needs tools.test.listing, the command that counts what a selection matches.";
        }

        if (settings.Listed is { } listed && (string.IsNullOrWhiteSpace(listed) || listed.Any(char.IsControl)))
        {
            return "tools.test.listed is empty or has a control character.";
        }

        if (settings.Listing is not { } listing)
        {
            return settings.Listed is not null ? "tools.test.listed needs tools.test.listing." : null;
        }

        if (settings.Selected is null || Count(listing, SelectionPlaceholder) != 1)
        {
            return $"tools.test.listing needs tools.test.selected, and must contain {SelectionPlaceholder} exactly once.";
        }

        if (string.IsNullOrWhiteSpace(listing) || listing.Any(char.IsControl) || listing.IndexOfAny(['"', '\'', '`']) >= 0)
        {
            return "tools.test.listing is empty, or has a control character or a quote character. Salon quotes the selection itself.";
        }

        return StandsAlone(listing) ? null : $"tools.test.listing must have a space before {SelectionPlaceholder}, and a space or nothing after it.";
    }

    private static bool StandsAlone(string selected)
    {
        var at = selected.IndexOf(SelectionPlaceholder, StringComparison.Ordinal);
        var end = at + SelectionPlaceholder.Length;
        return at > 0 && selected[at - 1] == ' ' && (end == selected.Length || selected[end] == ' ');
    }

    private static ToolCommand Settings(SalonConfig config, string tool) => tool == Build ? config.Tools.Build : config.Tools.Test;

    /// <summary>The command <see cref="Build"/> or <see cref="Test"/> runs, before any selection of tests.</summary>
    public static string? Command(SalonConfig config, string tool) =>
        Settings(config, tool).Command ?? config.Checks.GetValueOrDefault(tool);

    /// <summary>The command <see cref="Test"/> runs given a selection, the names shown as <c>&lt;name&gt;</c>; null where tests cannot be selected.</summary>
    public static string? SelectedCommand(SalonConfig config) =>
        config.Tools.Test is { Selected: { } selected } settings
            ? selected.Replace(SelectionPlaceholder, $"\"{Within(settings, $"{settings.Each.Replace(NamePlaceholder, "<name>", StringComparison.Ordinal)}{settings.Join}…")}\"", StringComparison.Ordinal)
            : null;

    private static ToolPlan Refuse(string reason) => new(null, reason);

    private static bool IsName(string? name) =>
        name is { Length: > 0 and <= LongestName } && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_');

    private static bool IsTemplateCharacter(char c) => char.IsAsciiLetterOrDigit(c) || TemplatePunctuation.Contains(c);

    internal static string Shown(string? name) => name is null ? "" : name.Length <= 40 ? name : name[..40] + "…";

    private static int Count(string text, string part) => text.Split(part).Length - 1;
}
