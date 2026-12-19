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

    /// <summary>
    /// Whether a process of that id runs, also one that may not be opened, and, where both its start and the
    /// process's are known, started then. Ends nothing.
    /// </summary>
    bool Runs(TaskOwner process);
}

public sealed class ProcessEnder : IProcessEnder
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    /// <summary>A test says no here for a process it has no way to put out of its own reach.</summary>
    internal Func<int, bool> MayOpen { get; init; } = _ => true;

    /// <param name="Held">Null where the process may not be opened, or had gone when it was looked for.</param>
    private sealed record Member(int Id, DateTimeOffset? Started, Process? Held);

    public bool Runs(TaskOwner process) => Runs(process, BrowserProcess.Listed());

    public IReadOnlyList<TaskOwner> End(TaskOwner process, IReadOnlyList<TaskOwner> spared)
    {
        var listed = BrowserProcess.Listed();
        if (!Runs(process, listed))
        {
            return [];
        }

        var began = listed.FirstOrDefault(p => p.Id == process.ProcessId).Started ?? ProcessIdentity.StartOf(process.ProcessId);
        if (spared.Any(s => Same(s, process.ProcessId, began))
            || RunsUnder([.. listed.Select(p => (p.Id, p.Parent))], process.ProcessId))
        {
            return [process];
        }

        // One that may not be opened is not ended, but what it started still is.
        var tree = new List<Member> { new(process.ProcessId, began ?? process.StartedAt, Held(process.ProcessId)) };
        try
        {
            // Read before anything is ended: elsewhere than Windows an orphan no longer says who started it.
            Gather(tree, listed, spared);
            Kill(tree[0].Held);

            // What was started while the first were being found.
            Gather(tree, BrowserProcess.Listed(), spared);
            foreach (var child in tree.Skip(1))
            {
                Kill(child.Held);
            }

            var stuck = tree.Where(one => one.Held is { } held && !Gone(held)).ToList();
            // Listed only now, so that what went while the others were waited for is not counted.
            var after = BrowserProcess.Listed();
            return
            [
                .. tree.Where(one => one.Held is null ? Runs(new TaskOwner(one.Id, one.Started), after) : stuck.Contains(one))
                    .Select(one => new TaskOwner(one.Id, one.Started)),
            ];
        }
        finally
        {
            tree.ForEach(one => one.Held?.Dispose());
        }
    }

    /// <summary>Adds the descendants of what is in the tree, leaving out what is spared and this process, with theirs.</summary>
    private void Gather(List<Member> tree, List<(int Id, int Parent, DateTimeOffset? Started)> listed, IReadOnlyList<TaskOwner> spared)
    {
        for (var i = 0; i < tree.Count; i++)
        {
            var parent = tree[i];

            // One not held may have gone and its id been given out again: what that process started is its own.
            if (parent.Held is null
                && listed.Any(p => p.Id == parent.Id && !Same(new TaskOwner(parent.Id, parent.Started), p.Id, p.Started)))
            {
                continue;
            }

            foreach (var (id, _, then) in listed.Where(p => p.Parent == parent.Id))
            {
                if (id == Environment.ProcessId || tree.Exists(p => p.Id == id))
                {
                    continue;
                }

                var child = Held(id);
                var started = (child is null ? null : ProcessIdentity.StartOf(child)) ?? then ?? ProcessIdentity.StartOf(id);

                // One older than its parent was started by an earlier process of the parent's id.
                if (started < parent.Started || spared.Any(s => Same(s, id, started)))
                {
                    child?.Dispose();
                    continue;
                }

                tree.Add(new(id, started, child));
            }
        }
    }

    // IsAlive is false for a process it may not look at, which the listing of Windows names all the same.
    private static bool Runs(TaskOwner process, List<(int Id, int Parent, DateTimeOffset? Started)> listed) =>
        ProcessIdentity.IsAlive(process.ProcessId, process.StartedAt)
        || OperatingSystem.IsWindows() && listed.Exists(p => Same(process, p.Id, p.Started));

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

    private Process? Held(int id)
    {
        if (!MayOpen(id))
        {
            return null;
        }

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

    private static void Kill(Process? process)
    {
        try
        {
            process?.Kill();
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
