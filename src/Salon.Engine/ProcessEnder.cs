using System.ComponentModel;
using System.Diagnostics;

namespace Salon.Engine;

/// <summary>Ends a process that drives a task or gives a turn, for an abort or a decline.</summary>
public interface IProcessEnder
{
    /// <summary>
    /// Ends the process and everything it started, and waits for them to be gone. What <paramref name="spared"/>
    /// names is left running, with all it started. Never ends the process that asks, nor one that process runs under.
    /// Returns what is still running of it and what it started, what is spared left out: nothing where all are gone,
    /// also where the process was gone already.
    /// </summary>
    IReadOnlyList<TaskOwner> End(TaskOwner process, IReadOnlyList<TaskOwner> spared);
}

public sealed class ProcessEnder : IProcessEnder
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    public IReadOnlyList<TaskOwner> End(TaskOwner process, IReadOnlyList<TaskOwner> spared)
    {
        if (!ProcessIdentity.IsAlive(process.ProcessId, process.StartedAt))
        {
            return [];
        }

        var parents = BrowserProcess.Parents();
        if (spared.Any(s => Same(s, process.ProcessId, ProcessIdentity.StartOf(process.ProcessId))) || RunsUnder(parents, process.ProcessId))
        {
            return [process];
        }

        if (Held(process.ProcessId) is not { } root)
        {
            return ProcessIdentity.IsAlive(process.ProcessId, process.StartedAt) ? [process] : [];
        }

        var tree = new List<Process> { root };
        try
        {
            // Read before anything is ended: elsewhere than Windows an orphan no longer says who started it.
            Gather(tree, parents, spared);
            Kill(root);

            // What was started while the first were being found.
            Gather(tree, BrowserProcess.Parents(), spared);
            foreach (var child in tree.Skip(1))
            {
                Kill(child);
            }

            return [.. tree.Where(one => !Gone(one)).Select(one => new TaskOwner(one.Id, ProcessIdentity.StartOf(one)))];
        }
        finally
        {
            tree.ForEach(p => p.Dispose());
        }
    }

    /// <summary>Adds the descendants of what is in the tree, leaving out what is spared and this process, with theirs.</summary>
    private static void Gather(List<Process> tree, List<(int Id, int Parent)> parents, IReadOnlyList<TaskOwner> spared)
    {
        for (var i = 0; i < tree.Count; i++)
        {
            var parent = tree[i].Id;
            var began = ProcessIdentity.StartOf(tree[i]);
            foreach (var (id, _) in parents.Where(p => p.Parent == parent))
            {
                if (id == Environment.ProcessId || tree.Exists(p => p.Id == id) || Held(id) is not { } child)
                {
                    continue;
                }

                // One older than its parent was started by an earlier process of the parent's id.
                var started = ProcessIdentity.StartOf(child);
                if (started < began || spared.Any(s => Same(s, id, started)))
                {
                    child.Dispose();
                    continue;
                }

                tree.Add(child);
            }
        }
    }

    private static bool RunsUnder(List<(int Id, int Parent)> parents, int ancestor)
    {
        var seen = new HashSet<int>();
        var at = Environment.ProcessId;
        while (seen.Add(at))
        {
            if (at == ancestor)
            {
                return true;
            }

            var next = parents.FirstOrDefault(p => p.Id == at).Parent;
            if (next == 0 || ProcessIdentity.StartOf(next) is { } older && ProcessIdentity.StartOf(at) is { } younger && older > younger)
            {
                return false;
            }

            at = next;
        }

        return false;
    }

    private static bool Same(TaskOwner owner, int id, DateTimeOffset? started) =>
        owner.ProcessId == id && (owner.StartedAt is not { } then || started is not { } now || (now - then).Duration() <= TimeSpan.FromSeconds(1));

    private static Process? Held(int id)
    {
        try
        {
            var process = Process.GetProcessById(id);
            _ = process.SafeHandle;
            return process;
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill();
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            // Gone already, or not to be ended: waiting for it says which.
        }
    }

    private static bool Gone(Process process)
    {
        try
        {
            return process.WaitForExit(Wait);
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }
}
