using System.Runtime.Versioning;
using System.Text;
using TestCost;

[assembly: SupportedOSPlatform("windows")]

// Run by measure.ps1:
//   tests   --out <md> [--hide <path>]... <trx> [<trx>]
//   profile --out <md> [--hide <path>]... --tree <checkout> --etl <file> --symbols <folder> --filter <filter>
var options = new Dictionary<string, List<string>>();
var files = new List<string>();
for (var i = 1; i < args.Length; i++)
{
    if (!args[i].StartsWith("--", StringComparison.Ordinal))
    {
        files.Add(args[i]);
        continue;
    }

    if (!options.TryGetValue(args[i], out var values))
    {
        options[args[i]] = values = [];
    }

    values.Add(args[++i]);
}

string Option(string name) => options[name][0];

try
{
    var text = args[0] switch
    {
        "tests" => TestResults.Summary(files),
        "profile" => Profile.Summary(Option("--tree"), Option("--filter"), Option("--etl"), Option("--symbols")),
        _ => throw new ArgumentException($"There is no command '{args[0]}'."),
    };

    var hidden = options.GetValueOrDefault("--hide") ?? [];
    File.WriteAllText(Option("--out"), Scrub.Paths(text, hidden), new UTF8Encoding(false));
    return 0;
}
catch (CommandFailedException failed)
{
    Console.Error.WriteLine(failed.Message);
    return 1;
}
