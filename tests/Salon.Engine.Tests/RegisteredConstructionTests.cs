using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using static Salon.Engine.Tests.RegisteredThingsSourceTests;

namespace Salon.Engine.Tests;

/// <summary>
/// The rule of <see cref="RegisteredThingsSourceTests"/> for what is constructed, held by the constructor the compiler
/// resolves for each object creation, so that how the type is written does not matter. It reads <c>.cs</c> files and runs
/// no source generator: a <c>.razor</c> file is the scan's alone, as are the things that are not constructed.
/// </summary>
public class RegisteredConstructionTests
{
    private const string Folder = "string folder, ResourceBudget budget, TimeProvider time";

    private static readonly Lazy<(string Name, MetadataReference Reference)[]> Platform = new(() =>
        [.. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Select(path => (Path.GetFileNameWithoutExtension(path), (MetadataReference)MetadataReference.CreateFromFile(path)))]);

    private sealed record Construction(string File, int Line, int Column, string Kind, string Expression);

    private sealed record Reading(IReadOnlyList<Construction> Constructions, IReadOnlyList<string> Unresolved);

    [Fact]
    public void Only_the_registrations_construct_what_a_class_needs_however_it_is_written()
    {
        var projects = Directory.EnumerateDirectories(SalonSources.Folder()).SelectMany(folder => Directory.EnumerateFiles(folder, "*.csproj"));
        var read = projects.Select(project => Read(Compile(project))).ToList();
        // A file that two projects compile is reported once.
        var all = new Reading(
            [.. read.SelectMany(one => one.Constructions).Distinct()],
            [.. read.SelectMany(one => one.Unresolved).Distinct()]);

        // Salon's own types are bound: were they not, nothing would be found and nothing would fail.
        Assert.Contains(all.Constructions, one => one is { File: "Salon.Cli/Composition.cs", Kind: DataFolder });
        // Written out whole: an assertion on the list would cut each line short of what to take instead.
        var failures = Failures(all).ToList();
        Assert.True(failures.Count == 0, string.Join('\n', failures));
    }

    // Each example with whether the text scan finds it too.
    [Theory]
    [InlineData("", "object Make(" + Folder + ") { var queue = new ResourceQueue(folder, budget, time); return queue; }", true)]
    [InlineData("", "ResourceQueue Make(" + Folder + ") { return new(folder, budget, time); }", false)]
    [InlineData("", "private ResourceQueue _queue = null!; void Set(" + Folder + ") { _queue = new(folder, budget, time); }", false)]
    [InlineData("", "static void Take(ResourceQueue queue) { } void Give(" + Folder + ") { Take(new(folder, budget, time)); }", false)]
    [InlineData("using Waiting = Salon.Engine.ResourceQueue;", "object Make(" + Folder + ") => new Waiting(folder, budget, time);", false)]
    public void The_check_rejects_a_construction_outside_the_registrations_in_each_form(string usings, string members, bool scanFinds)
    {
        var source = Source(usings, members);

        var failure = Assert.Single(Failures(Read(Example("Salon.Engine/Example.cs", source))));

        Assert.Matches(@"^Salon\.Engine/Example\.cs:\d+: new[ \w]*\(folder, budget, time\): take IResourceQueue instead$", failure);
        Assert.Equal(scanFinds, Found(source).Any());
    }

    [Theory]
    [InlineData("Salon.Cli/Composition.cs", true)]
    // Excepted, but for another kind.
    [InlineData("Salon.Engine/EngineServices.cs", false)]
    public void The_check_allows_a_construction_only_in_a_file_excepted_for_its_kind(string file, bool allowed)
    {
        var read = Read(Example(file, Source("", "object Make(" + Folder + ") { return new ResourceQueue(folder, budget, time); }")));

        Assert.Single(read.Constructions);
        Assert.Equal(allowed, !Failures(read).Any());
    }

    [Fact]
    public void The_check_allows_an_unrelated_type_of_the_same_short_name_which_the_scan_does_not()
    {
        var source = Source("", "sealed class DataFolder; object Make() => new DataFolder(); DataFolder Other() => new();");

        Assert.Empty(Failures(Read(Example("Salon.Engine/Example.cs", source))));
        Assert.Equal([DataFolder, DataFolder], Found(source).Select(one => one.Kind));
    }

    [Theory]
    [InlineData("object Make() => new Nowhere();")]
    [InlineData("object Make() => new ResourceQueue();")]
    [InlineData("object Make() => new Action(Nowhere);")]
    public void A_creation_whose_constructor_does_not_resolve_fails_the_check(string members) =>
        Assert.Single(Failures(Read(Example("Salon.Engine/Example.cs", Source("", members)))));

    [Fact]
    public void A_type_parameter_and_a_delegate_are_created_with_no_constructor_to_resolve() =>
        Assert.Empty(Failures(Read(Example("Salon.Engine/Example.cs",
            Source("", "T Make<T>() where T : new() => new T(); T Other<T>() where T : new() => new(); object Bind() => new Action(Done); void Done() { }")))));

    [Fact]
    public void A_project_that_is_not_compiled_fails_the_check()
    {
        var failure = Assert.ThrowsAny<Xunit.Sdk.XunitException>(
            () => Compile(Path.Combine(SalonSources.Folder(), "Salon.Unbuilt", "Salon.Unbuilt.csproj")));

        Assert.Contains("Salon.Unbuilt", failure.Message);
    }

    private static string Source(string usings, string members) =>
        $"using System;\nusing Salon.Core;\nusing Salon.Engine;\n{usings}\nclass Example\n{{\n    {members}\n}}\n";

    private static CSharpCompilation Example(string file, string source) =>
        CSharpCompilation.Create("Example", [CSharpSyntaxTree.ParseText(source, path: file)],
            Platform.Value.Select(one => one.Reference), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    /// <summary>
    /// A project of <c>src</c> as its build compiles it, less what source generators add: its files and links, and the
    /// global usings the build wrote for the configuration and framework these tests run from. Each file is named by its
    /// path under <c>src</c>.
    /// </summary>
    private static CSharpCompilation Compile(string project)
    {
        var folder = Path.GetDirectoryName(project)!;
        var name = Path.GetFileNameWithoutExtension(project);
        var built = new DirectoryInfo(AppContext.BaseDirectory);
        var (configuration, framework) = (built.Parent!.Name, built.Name);
        var usings = Path.Combine(folder, "obj", configuration, framework, $"{name}.GlobalUsings.g.cs");
        Assert.True(File.Exists(usings), $"{name} is not compiled: {usings} is missing.");

        var settings = XDocument.Load(project);
        List<string> Items(string attribute) =>
            [.. settings.Descendants("Compile").Attributes(attribute).Select(one => one.Value.Replace('\\', Path.DirectorySeparatorChar))];
        var removed = Items("Remove");
        var linked = Items("Include");
        // The only forms read here: a project that writes another would be compiled with the wrong files.
        Assert.All(removed, pattern => Assert.EndsWith($"{Path.DirectorySeparatorChar}**", pattern));
        Assert.All(linked, file => Assert.DoesNotContain('*', file));

        string[] skipped = ["bin", "obj", .. removed.Select(pattern => pattern[..^3])];
        var files = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file => !skipped.Any(one => Path.GetRelativePath(folder, file).StartsWith(one + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
            .Concat(linked.Select(file => Path.GetFullPath(Path.Combine(folder, file))))
            .Append(usings);
        var options = new CSharpParseOptions(LanguageVersion.Latest,
            preprocessorSymbols: [configuration.ToUpperInvariant(), "NET", framework.ToUpperInvariant().Replace('.', '_')]);
        var trees = files.Select(file => CSharpSyntaxTree.ParseText(
            File.ReadAllText(file), options, Path.GetRelativePath(SalonSources.Folder(), file).Replace('\\', '/')));

        var assembly = (string?)settings.Descendants("AssemblyName").SingleOrDefault() ?? name;
        var outputKind = (string?)settings.Descendants("OutputType").SingleOrDefault() == "Exe" ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary;
        // Its own built assembly is left out, so that its types are those of its source.
        return CSharpCompilation.Create(assembly, trees,
            Platform.Value.Where(one => one.Name != assembly).Select(one => one.Reference), new CSharpCompilationOptions(outputKind));
    }

    /// <summary>The object creations of a compilation that make a constructed kind, and those that resolve to no constructor.</summary>
    private static Reading Read(CSharpCompilation compilation)
    {
        var kinds = Constructed
            .SelectMany(one => one.Types.Select(type => (Type: (type.Assembly.GetName().Name!, type.FullName!), one.Kind)))
            .ToDictionary(one => one.Type, one => one.Kind);
        var constructions = new List<Construction>();
        var unresolved = new List<string>();
        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var creation in tree.GetRoot().DescendantNodes().OfType<BaseObjectCreationExpressionSyntax>())
            {
                var at = tree.GetLineSpan(creation.Span).StartLinePosition;
                var expression = string.Join(' ', creation.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                if (model.GetSymbolInfo(creation).Symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor)
                {
                    var type = constructor.ContainingType;
                    if (kinds.TryGetValue((type.ContainingAssembly.Name, FullName(type)), out var kind))
                    {
                        constructions.Add(new Construction(tree.FilePath, at.Line + 1, at.Character + 1, kind, expression));
                    }
                }
                // A type parameter and a delegate have no constructor to name; a delegate of what does not resolve is invalid.
                else if (model.GetOperation(creation) is not (ITypeParameterObjectCreationOperation or IDelegateCreationOperation { Target: not IInvalidOperation }))
                {
                    unresolved.Add($"{tree.FilePath}:{at.Line + 1}: {expression}");
                }
            }
        }

        return new Reading(constructions, unresolved);
    }

    /// <summary>A type's name as reflection writes it.</summary>
    private static string FullName(INamedTypeSymbol type) =>
        type.ContainingType is { } outer ? $"{FullName(outer)}+{type.MetadataName}"
        : type.ContainingNamespace is { IsGlobalNamespace: false } space ? $"{space.ToDisplayString()}.{type.MetadataName}"
        : type.MetadataName;

    private static IEnumerable<string> Failures(Reading read) =>
        read.Unresolved.Select(one => $"{one}: no constructor resolves, so what is made cannot be told")
            .Concat(read.Constructions
                .Where(one => !(Excepted.TryGetValue(one.File, out var excepted) && excepted.May.Contains(one.Kind)))
                .Select(one => $"{one.File}:{one.Line}: {one.Expression}: take {Constructed.Single(kind => kind.Kind == one.Kind).Instead} instead"));
}
