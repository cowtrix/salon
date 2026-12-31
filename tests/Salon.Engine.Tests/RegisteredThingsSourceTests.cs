using System.Text.RegularExpressions;
using Salon.Cli;
using Salon.Providers;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Engine.Tests;

/// <summary>
/// Only the programs' registrations make the things a program chooses for itself, so that no class can fall back
/// on one of its own. The scan reads text: it does not see a <c>new(...)</c> whose type is written neither after
/// <c>new</c> nor where the member or variable is declared.
/// </summary>
public class RegisteredThingsSourceTests
{
    private const string Clock = "clock";
    internal const string Runner = "command runner";
    internal const string Provider = "provider";
    internal const string SourceControl = "source control";
    internal const string Queue = "queue";
    internal const string DataFolder = "data folder";
    internal const string Limit = "spending limit";
    private const string Services = "service provider";

    /// <summary>The kinds that are constructed, each with its types and what a class takes in place of making one.</summary>
    internal static readonly (string Kind, Type[] Types, string Instead)[] Constructed =
    [
        (Runner, [typeof(ShellCommandRunner)], "ICommandRunner"),
        (Provider, ShippedProviders(), "IAgentProvider"),
        (SourceControl, [typeof(GitSourceControl), typeof(SimulatedSourceControl)], "ISourceControl"),
        (Queue, [typeof(ResourceQueue)], "IResourceQueue"),
        (DataFolder, [typeof(Salon.Host.DataFolder)], "the registered DataFolder"),
        (Limit, [typeof(SpendingLimit)], "SpendingLimitFactory"),
    ];

    private static readonly (string Kind, Regex Pattern)[] Patterns =
    [
        (Clock, new(@"\b(?:TimeProvider\.System|DateTimeOffset\.(?:Utc)?Now)\b")),
        .. Constructed.SelectMany(one => Made(one.Kind, string.Join('|', one.Types.Select(type => Regex.Escape(type.Name))))),
        (DataFolder, new(@"\bSalonHome\.Root\b")),
        (Services, new(@"\bIServiceProvider\b")),
    ];

    /// <summary>The files that may, each with what it may do there and why.</summary>
    internal static readonly Dictionary<string, (string[] May, string Why)> Excepted = new()
    {
        ["Salon.Cli/Composition.cs"] = ([Clock, Queue, DataFolder], "the command line program's registrations"),
        ["Salon.Providers.ClaudeCode/ClaudeCodeRegistration.cs"] = ([Provider], "the adapter's registration, whose factory makes its provider"),
        ["Salon.Providers.Codex/CodexRegistration.cs"] = ([Provider], "the adapter's registration, whose factory makes its provider"),
        ["Salon.Providers.Fake/FakeRegistration.cs"] = ([Provider], "the adapter's registration, whose factory makes its provider"),
        ["Salon.Engine/EngineServices.cs"] = ([Runner], "the engine's registrations, which every program adds"),
        ["Salon.Engine/Factories.cs"] = ([Limit], "the registered factory of spending limits: it makes one from what was registered"),
        ["Salon.Host/HostApp.cs"] = ([Queue, Services], "the server's registrations"),
        ["Salon.Launcher/Program.cs"] = ([DataFolder], "the launcher, which registers nothing and looks in salon's folder for the build to start"),
        ["Salon.SourceControl.Simulated/SimulatedSourceControl.cs"] = ([Clock, SourceControl], "the simulation, which stands in for a repository and dates its own commits"),
    };

    [Fact]
    public void Only_the_registrations_make_what_a_class_needs_and_no_class_takes_the_service_provider()
    {
        var sources = SalonSources.Folder();
        var files = Directory.EnumerateFiles(sources, "*", SearchOption.AllDirectories)
            .Where(file => Path.GetExtension(file) is ".cs" or ".razor")
            .Select(file => Path.GetRelativePath(sources, file).Replace('\\', '/'))
            .Where(file => !file.Split('/').Any(part => part is "bin" or "obj"))
            .ToList();
        Assert.Contains("Salon.Engine/Driver.cs", files);
        Assert.Contains(files, file => file.EndsWith(".razor", StringComparison.Ordinal));

        var found = files.SelectMany(file => Found(File.ReadAllText(Path.Combine(sources, file))).Select(one => (File: file, one.Kind, one.Text))).ToList();

        Assert.Empty(found
            .Where(one => !(Excepted.TryGetValue(one.File, out var excepted) && excepted.May.Contains(one.Kind)))
            .Select(one => $"{one.File}: {one.Kind}: {one.Text}"));
        // An exception that no longer excepts anything is taken off the list.
        Assert.All(
            Excepted.SelectMany(file => file.Value.May.Select(kind => (File: file.Key, Kind: kind))),
            one => Assert.Contains(found, f => f.File == one.File && f.Kind == one.Kind));
    }

    [Theory]
    [InlineData("_time = time ?? TimeProvider.System;", Clock)]
    [InlineData("var at = DateTimeOffset.Now;", Clock)]
    [InlineData("var at = DateTimeOffset.UtcNow;", Clock)]
    [InlineData("_runner = runner ?? new ShellCommandRunner(sourceControl);", Runner)]
    [InlineData("_provider = provider ?? new Salon.Providers.ClaudeCode.ClaudeCodeProvider(time);", Provider)]
    [InlineData("_provider = new Salon.Providers.Fake.FakeProvider(script);", Provider)]
    [InlineData("_provider = new Salon.Providers.Codex.CodexProvider(path);", Provider)]
    [InlineData("public ISourceControl Source { get; } = new SimulatedSourceControl();", SourceControl)]
    [InlineData("_queue = queue ?? new ResourceQueue(folder, budget, time);", Queue)]
    [InlineData("private ResourceQueue Own() => new(folder, budget, time);", Queue)]
    [InlineData("var data = new DataFolder(folder);", DataFolder)]
    [InlineData("var data = given ?? SalonHome.Root;", DataFolder)]
    [InlineData("SpendingLimit limit =\n    new(root, sourceControl, time, null, null, null);", Limit)]
    [InlineData("public sealed class Feed(IServiceProvider services)", Services)]
    [InlineData("@inject IServiceProvider Services", Services)]
    public void The_scan_finds_each_thing_it_fails_on(string line, string kind) =>
        Assert.Equal([kind], Found(line).Select(one => one.Kind));

    [Theory]
    [InlineData("public sealed class Feed(TimeProvider time, ICommandRunner runner, IResourceQueue? queue)")]
    [InlineData("var limit = limits.For(root);")]
    [InlineData("return new ResourceQueueState([], []);")]
    public void The_scan_passes_taking_one_of_these_things_and_asking_a_factory_for_one(string line) => Assert.Empty(Found(line));

    internal static IEnumerable<(string Kind, string Text)> Found(string source) =>
        Patterns.SelectMany(pattern => pattern.Pattern.Matches(source).Select(match => (pattern.Kind, match.Value)));

    /// <summary>
    /// The provider classes of every shipped adapter, so that a new one's joins the checks by itself. Each registration is
    /// asked by itself: one that yields none would be hidden in the whole list.
    /// </summary>
    private static Type[] ShippedProviders() =>
        [.. ProviderRegistrations.Shipped.All.SelectMany(registration =>
        {
            var providers = registration.Make.Method.DeclaringType!.Assembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract && type.IsAssignableTo(typeof(IAgentProvider)))
                .ToList();
            Assert.True(providers.Count > 0, $"The adapter of the registration '{registration.Name}' has no provider class to scan for.");
            return providers;
        })];

    /// <summary>One of the types made: named after <c>new</c>, or where what a bare <c>new</c> fills is declared.</summary>
    private static (string Kind, Regex Pattern)[] Made(string kind, string types) =>
    [
        (kind, new($@"\bnew\s+(?:\w+\.)*(?:{types})\b")),
        (kind, new($@"\b(?:{types})\??\s+\w+\s*(?:\([^()]*\)\s*)?(?:\{{[^{{}}]*\}}\s*)?=>?\s*new\s*[({{]")),
    ];
}
