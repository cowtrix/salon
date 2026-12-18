using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>A budget file or a queue file that cannot be read or understood; the message names the file.</summary>
public class ResourceQueueException(string message) : Exception(message);

/// <summary>Another process holds the queue's lock: nothing is wrong, and the same change can be tried again.</summary>
public sealed class ResourceQueueBusyException(string message) : ResourceQueueException(message);

/// <summary>
/// The size of the machine's budget: what the budget file in the data folder says for each resource, and for
/// any it leaves out, three quarters of what the machine reports.
/// </summary>
public static class MachineBudget
{
    public const string FileName = "budget.json";

    /// <summary>The share of the machine's memory and processors that is lent to commands when the file does not say.</summary>
    public const int ShareNumerator = 3;

    public const int ShareDenominator = 4;

    /// <summary>As <see cref="ResourceQueue.Stamp"/>, of the budget file.</summary>
    public static (long Length, DateTime Written)? Stamp(string dataFolder)
    {
        var file = new FileInfo(Path.Combine(dataFolder, FileName));
        return file.Exists ? (file.Length, file.LastWriteTimeUtc) : null;
    }

    /// <param name="dataFolder">The machine's data folder, given as to <see cref="ArchivedTasks"/>.</param>
    /// <param name="memoryBytes">What the machine reports; the system is asked when left out. Tests give their own.</param>
    /// <param name="processors">As <paramref name="memoryBytes"/>.</param>
    public static ResourceBudget Read(string dataFolder, long? memoryBytes = null, int? processors = null)
    {
        var path = Path.Combine(dataFolder, FileName);
        var reportedMemory = memoryBytes ?? GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        var reportedProcessors = processors ?? Environment.ProcessorCount;

        var memoryMb = Share(reportedMemory / (1024 * 1024));
        var cpus = Share(reportedProcessors);

        var text = ReadFile(path);
        if (text is not null)
        {
            try
            {
                using var document = JsonDocument.Parse(text);
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    throw new ResourceQueueException($"The budget at {path} cannot be understood: it is not an object. Mend it or delete it.");
                }

                foreach (var property in document.RootElement.EnumerateObject())
                {
                    switch (property.Name)
                    {
                        case ResourceNames.Memory:
                            memoryMb = Amount(path, property);
                            break;
                        case ResourceNames.Processors:
                            cpus = Amount(path, property);
                            break;
                        default:
                            throw new ResourceQueueException(
                                $"The budget at {path} cannot be understood: '{property.Name}' is not a resource ({ResourceNames.Memory}, {ResourceNames.Processors}). Mend it or delete it.");
                    }
                }
            }
            catch (JsonException e)
            {
                throw new ResourceQueueException($"The budget at {path} cannot be understood: {e.Message} Mend it or delete it.");
            }
        }

        return ResourceBudget.Of(memoryMb, cpus);
    }

    private static int Share(long reported) =>
        (int)Math.Clamp(reported * ShareNumerator / ShareDenominator, 1, int.MaxValue);

    private static int Amount(string path, JsonProperty property)
    {
        if (property.Value.ValueKind != JsonValueKind.Number || !property.Value.TryGetInt32(out var amount) || amount < 1)
        {
            throw new ResourceQueueException($"The budget at {path} cannot be understood: '{property.Name}' must be a whole number above zero. Mend it or delete it.");
        }

        return amount;
    }

    private static string? ReadFile(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ResourceQueueException($"The budget at {path} could not be read: {e.Message}");
        }
    }
}
