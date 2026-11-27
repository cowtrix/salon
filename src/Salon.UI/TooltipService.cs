namespace Salon.UI;

/// <summary>
/// A tip that code gives to an element by its id. It holds one at a time: giving another replaces it. Hints that are
/// plain data on an element (<c>data-tip</c>) do not pass through here; the script reads those itself.
/// </summary>
public sealed class TooltipService
{
    public string? TargetId { get; private set; }

    public string? Text { get; private set; }

    public bool Showing => TargetId is not null && !string.IsNullOrEmpty(Text);

    /// <summary>Raised when the held tip is set, replaced or cleared.</summary>
    public event Action? Changed;

    public void Show(string targetId, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetId);
        if (string.IsNullOrEmpty(text))
        {
            Hide();
            return;
        }

        if (TargetId == targetId && Text == text)
        {
            return;
        }

        TargetId = targetId;
        Text = text;
        Changed?.Invoke();
    }

    public void Hide()
    {
        if (TargetId is null && Text is null)
        {
            return;
        }

        TargetId = null;
        Text = null;
        Changed?.Invoke();
    }
}
