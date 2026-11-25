// Stands in for an installed version: says what it was given and exits as told.
// As a check command, `wait-for <file>` holds a task in mid-step until the file appears.
if (args is ["wait-for", var file])
{
    File.WriteAllText(file + ".waiting", Environment.ProcessId.ToString());
    while (!File.Exists(file))
    {
        Thread.Sleep(50);
    }

    return 0;
}

foreach (var argument in args)
{
    Console.Out.WriteLine($"[{argument}]");
}

return int.Parse(Environment.GetEnvironmentVariable("STUB_EXIT") ?? "0");
