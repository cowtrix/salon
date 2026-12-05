using Microsoft.AspNetCore.Components;

namespace Salon.UI;

/// <summary>A page that renders again whenever the feed changes.</summary>
public abstract class FeedComponent : ComponentBase, IDisposable
{
    private bool _disposed;

    [Inject]
    protected ITaskFeed Feed { get; set; } = default!;

    protected override void OnInitialized() => Feed.Changed += OnFeedChanged;

    public void Dispose()
    {
        _disposed = true;
        Feed.Changed -= OnFeedChanged;
        OnDisposed();
        GC.SuppressFinalize(this);
    }

    protected virtual void OnDisposed()
    {
    }

    /// <summary>Renders again. Safe to call on any thread, as a listener to another feed is.</summary>
    protected void OnFeedChanged() => _ = InvokeAsync(() =>
    {
        if (!_disposed)
        {
            StateHasChanged();
        }
    });
}
