using Salon.UI;

namespace Salon.Mock;

/// <summary>
/// The machine's budget for a made-up world: what <see cref="MockWorld.Machine"/> says, changing when the world does.
/// Idle, which hides the page's block, in every scene but those that have work queued.
/// </summary>
public sealed class MockMachineFeed : IMachineFeed
{
    private readonly MockWorld _world;

    public MockMachineFeed(MockWorld world) => _world = world;

    public MachineView Machine => _world.Machine;

    public event Action? Changed
    {
        add => _world.Changed += value;
        remove => _world.Changed -= value;
    }
}
