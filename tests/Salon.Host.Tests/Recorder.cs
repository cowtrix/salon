using System.Reflection;
using Salon.Core;
using Salon.UI;
using Salon.UI.World;

namespace Salon.Host.Tests;

/// <summary>Stands in for any interface of the page's, and records the members that reached it.</summary>
public class Recorder : DispatchProxy
{
    private List<string> _reached = [];

    public static T Of<T>(List<string> reached) where T : class
    {
        var made = Create<T, Recorder>();
        ((Recorder)(object)made)._reached = reached;
        return made;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        _reached.Add(targetMethod!.Name);
        var answer = targetMethod.ReturnType;
        return answer == typeof(void) ? null
            : answer == typeof(IReadOnlyList<string>) ? Array.Empty<string>()
            : answer == typeof(Task<CommandOutcome>) ? Task.FromResult(new CommandOutcome(true, "Done."))
            : answer == typeof(Task<string?>) ? Task.FromResult<string?>(null)
            : answer == typeof(Task<FolderListing>) ? Task.FromResult(new FolderListing("", null, []))
            : answer == typeof(Task<(SpecialistControlState?, string?)>) ? Task.FromResult<(SpecialistControlState?, string?)>((null, null))
            : answer == typeof(Task<(ListenerView?, string?)>) ? Task.FromResult<(ListenerView?, string?)>((null, null))
            : answer == typeof(Task<(IReadOnlyList<string>, string?)>) ? Task.FromResult<(IReadOnlyList<string>, string?)>(([], null))
            : throw new NotSupportedException($"No answer for {targetMethod.Name}.");
    }
}
