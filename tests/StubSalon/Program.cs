// Stands in for an installed version: says what it was given and exits as told.
// As a check command, `wait-for <file>` holds a task in mid-step until the file appears.
// As the program a launcher starts, `--stand-in <folder>` records what it was given, the files it names included, in a
// new `launch-*.json` there, and answers as the files `says`, `complains`, `exits` and `holds` of that folder have it.
// With no `says` it says that the task `stand-in` is being driven.
using System.Text;
using System.Text.Json;

// As salon writes, which its launcher of tasks reads.
Console.OutputEncoding = new UTF8Encoding(false);

if (args is ["wait-for", var file])
{
    File.WriteAllText(file + ".waiting", Environment.ProcessId.ToString());
    while (!File.Exists(file))
    {
        Thread.Sleep(50);
    }

    return 0;
}

if (args is ["--stand-in", var folder, .. var given])
{
    var files = given.Where(a => Path.IsPathRooted(a) && File.Exists(a)).Distinct().ToDictionary(a => a, File.ReadAllText);
    var record = Path.Combine(folder, $"launch-{DateTime.UtcNow.Ticks:D19}-{Environment.ProcessId}");
    File.WriteAllText(record + ".part", JsonSerializer.Serialize(new { Arguments = given, Files = files, WorkingFolder = Environment.CurrentDirectory, ProcessId = Environment.ProcessId }));
    File.Move(record + ".part", record + ".json");

    string? Told(string name) => File.Exists(Path.Combine(folder, name)) ? File.ReadAllText(Path.Combine(folder, name)) : null;
    Console.Error.Write(Told("complains") ?? "");
    Console.Out.Write(Told("says") ?? "driving stand-in\n");
    Console.Out.Flush();
    // Goes on as a driver does after it has said so, until let go; not for ever where a test failed to.
    for (var waited = 0; Told("holds") is not null && waited < 1200; waited++)
    {
        Thread.Sleep(50);
    }

    return int.Parse(Told("exits") ?? "0");
}

foreach (var argument in args)
{
    Console.Out.WriteLine($"[{argument}]");
}

return int.Parse(Environment.GetEnvironmentVariable("STUB_EXIT") ?? "0");
