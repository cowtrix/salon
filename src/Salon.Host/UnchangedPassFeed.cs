using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>Gives the page of spending the tests that passed unchanged in the listed repositories. It writes nothing.</summary>
internal sealed class UnchangedPassFeed(ITaskFeed tasks, string dataFolder) : IUnchangedPassFeed
{
    public IReadOnlyList<UnchangedPass>? Passes() =>
        new UnchangedPassStore(dataFolder).Of([.. tasks.Repositories.Select(r => KeyValuePair.Create(r.Key, r.Path))]);
}
