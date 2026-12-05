using Microsoft.AspNetCore.Components;

namespace Salon.UI;

/// <summary>A part of the page that sends moves, and renders again when a held move changes.</summary>
public abstract class SendingComponent : ComponentBase, IDisposable
{
    private bool _disposed;

    [Inject]
    protected SentMoves Sent { get; set; } = default!;

    /// <summary>Whether the person has left what this drew, so that an answer is no longer to move them.</summary>
    protected bool Left => _disposed;

    protected override void OnInitialized() => Sent.Changed += OnSent;

    public void Dispose()
    {
        _disposed = true;
        Sent.Changed -= OnSent;
        OnDisposed();
        GC.SuppressFinalize(this);
    }

    protected virtual void OnDisposed()
    {
    }

    /// <summary>Called before rendering again for a held move that changed.</summary>
    protected virtual void OnMoveChanged()
    {
    }

    private void OnSent() => _ = InvokeAsync(() =>
    {
        if (!_disposed)
        {
            OnMoveChanged();
            StateHasChanged();
        }
    });
}
