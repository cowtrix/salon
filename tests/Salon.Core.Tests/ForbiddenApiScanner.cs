using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Salon.Core.Tests;

/// <summary>Finds uses of APIs that do I/O or read the clock, by reading an assembly's reference tables.</summary>
internal static class ForbiddenApiScanner
{
    private static readonly HashSet<string> Types =
    [
        "System.IO.File",
        "System.IO.Directory",
        "System.IO.FileStream",
        "System.IO.FileInfo",
        "System.IO.DirectoryInfo",
        "System.IO.StreamReader",
        "System.IO.StreamWriter",
        "System.Diagnostics.Process",
        "System.Diagnostics.Stopwatch",
        "System.TimeProvider",
        "System.Threading.Timer",
        "System.Threading.PeriodicTimer",
        "System.Random",
    ];

    private static readonly HashSet<string> Members =
    [
        "System.IO.Path::GetTempPath",
        "System.Environment::GetEnvironmentVariable",
        "System.Environment::GetEnvironmentVariables",
        "System.Environment::get_TickCount",
        "System.Environment::get_TickCount64",
        "System.DateTime::get_Now",
        "System.DateTime::get_UtcNow",
        "System.DateTimeOffset::get_Now",
        "System.DateTimeOffset::get_UtcNow",
        "System.Guid::NewGuid",
        "System.Threading.Tasks.Task::Delay",
    ];

    public static IReadOnlyList<string> Scan(string assemblyPath)
    {
        using var stream = File.OpenRead(assemblyPath);
        using var pe = new PEReader(stream);
        var metadata = pe.GetMetadataReader();
        var hits = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var handle in metadata.TypeReferences)
        {
            var (ns, name) = Name(metadata, handle);
            if (Types.Contains($"{ns}.{name}") || ns == "System.Net" || ns.StartsWith("System.Net.", StringComparison.Ordinal))
            {
                hits.Add($"{ns}.{name}");
            }
        }

        foreach (var handle in metadata.MemberReferences)
        {
            var member = metadata.GetMemberReference(handle);
            if (member.Parent.Kind != HandleKind.TypeReference)
            {
                continue;
            }

            var (ns, name) = Name(metadata, (TypeReferenceHandle)member.Parent);
            var full = $"{ns}.{name}::{metadata.GetString(member.Name)}";
            if (Members.Contains(full))
            {
                hits.Add(full);
            }
        }

        return [.. hits];
    }

    private static (string Namespace, string Name) Name(MetadataReader metadata, TypeReferenceHandle handle)
    {
        var type = metadata.GetTypeReference(handle);
        return (metadata.GetString(type.Namespace), metadata.GetString(type.Name));
    }
}
