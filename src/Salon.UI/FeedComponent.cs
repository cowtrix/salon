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
        GC.SuppressFinalize(this);
    }

    private void OnFeedChanged() => _ = InvokeAsync(() =>
    {
        if (!_disposed)
        {
            StateHasChanged();
        }
    });
}
