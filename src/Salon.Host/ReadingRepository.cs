using System.Reflection;
using Salon.SourceControl;

namespace Salon.Host;

/// <summary>
/// A repository that answers <c>ResolveBranch</c>, <c>BranchExists</c> and <c>Head</c> once for each argument until
/// <see cref="Forget"/> is called, so that what a reading asks of it in several places costs one call. Every other call
/// goes through.
/// </summary>
// Public because DispatchProxy cannot build a proxy over a type it cannot see.
public class ReadingRepository : DispatchProxy
{
    private static readonly HashSet<string> Remembered = [nameof(IRepository.ResolveBranch), nameof(IRepository.BranchExists), nameof(IRepository.Head)];

    private readonly Dictionary<string, object?> _answers = [];
    private IRepository _inner = null!;

    internal static IRepository Over(IRepository inner)
    {
        var proxy = Create<IRepository, ReadingRepository>();
        ((ReadingRepository)(object)proxy)._inner = inner;
        return proxy;
    }

    /// <summary>Makes the next call of each kind go to the repository.</summary>
    internal static void Forget(IRepository repository)
    {
        if (repository is ReadingRepository reading)
        {
            reading._answers.Clear();
        }
    }

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        if (!Remembered.Contains(method!.Name))
        {
            return Call(method, args);
        }

        var asked = $"{method.Name}:{string.Join('|', args ?? [])}";
        if (_answers.TryGetValue(asked, out var held))
        {
            return held;
        }

        return _answers[asked] = Call(method, args);
    }

    private object? Call(MethodInfo method, object?[]? args)
    {
        try
        {
            return method.Invoke(_inner, args);
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }
}
