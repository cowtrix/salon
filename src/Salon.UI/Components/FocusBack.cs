using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Salon.UI.Components;

/// <summary>What focus.js does: it gives the focus back once a dialog or a form has closed, and keeps Tab in a dialog.</summary>
internal static class FocusBack
{
    /// <summary>Focuses the opener, unless the person has put the focus somewhere else meanwhile.</summary>
    public static Task GiveBackAsync(this IJSRuntime script, ElementReference opener) =>
        script.GiveBackAsync(async () => await opener.FocusAsync());

    /// <summary>The same, where what takes the focus is not one element.</summary>
    public static Task GiveBackAsync(this IJSRuntime script, Func<Task> focus) => Run(script, async module =>
    {
        if (!await module.InvokeAsync<bool>("held"))
        {
            await focus();
        }
    });

    /// <summary>Keeps Tab and Shift+Tab inside every dialog that <see cref="ModalBackdrop"/> draws, from now on.</summary>
    public static Task KeepInsideAsync(this IJSRuntime script) =>
        Run(script, async module => await module.InvokeVoidAsync("keepInside"));

    /// <summary>Scrolls the element into view, leaving the focus where it is.</summary>
    public static Task RevealAsync(this IJSRuntime script, ElementReference element) =>
        Run(script, async module => await module.InvokeVoidAsync("reveal", element));

    private static async Task Run(IJSRuntime script, Func<IJSObjectReference, Task> what)
    {
        try
        {
            await using var module = await script.InvokeAsync<IJSObjectReference>("import", "./_content/Salon.UI/focus.js");
            await what(module);
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException or InvalidOperationException or OperationCanceledException)
        {
        }
    }
}
