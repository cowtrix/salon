using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>Gives the page of spending the tests that passed unchanged in the listed repositories, as last read. It writes nothing.</summary>
internal sealed class UnchangedPassFeed(ITaskFeed tasks, string dataFolder, ILogger<UnchangedPassFeed>? logger = null)
    : HeldFeed(tasks, logger), IUnchangedPassFeed
{
    // Empty until the first reading: null would say that they cannot be read.
    private volatile IReadOnlyList<UnchangedPass>? _held = [];

    public IReadOnlyList<UnchangedPass>? Passes() => _held;

    protected override bool Read(IReadOnlyList<RepositoryView> listed)
    {
        var next = new UnchangedPassStore(dataFolder).Of([.. listed.Select(r => KeyValuePair.Create(r.Key, r.Path))]);
        var before = _held;
        if (next is null ? before is null : before is not null && next.SequenceEqual(before))
        {
            return false;
        }

        _held = next;
        return true;
    }
}
