namespace Salon.UI;

/// <summary>
/// The steps of which a panel now draws the line that says where they stand in the queue for resources, so that a badge
/// above the panel leaves that cause unsaid. A panel tells once it is drawn, and a badge is redrawn after it.
/// </summary>
public sealed class QueueLines
{
    private readonly Dictionary<object, string> _panels = [];

    /// <summary>Raised only where what a panel tells differs from what it told before, so that a redraw it causes raises no other.</summary>
    public event Action? Changed;

    /// <summary>Whether a panel draws the line for <paramref name="step"/>, or for any step where that is null.</summary>
    public bool Shows(string? step = null) => step is null ? _panels.Count > 0 : _panels.ContainsValue(step);

    /// <summary>Told by a panel of the step it draws such a line for; null where it draws none, as when it goes.</summary>
    public void Tell(object panel, string? step)
    {
        if (_panels.GetValueOrDefault(panel) == step)
        {
            return;
        }

        if (step is null)
        {
            _panels.Remove(panel);
        }
        else
        {
            _panels[panel] = step;
        }

        Changed?.Invoke();
    }
}
