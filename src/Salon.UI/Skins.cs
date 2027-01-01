using Microsoft.JSInterop;

namespace Salon.UI;

public sealed record Skin(string Name, string Address, string Label);

/// <summary>The ways the world can be shown. Each is a page; "/" leads to the one last opened.</summary>
public static class Skins
{
    public const string StorageKey = "salon.skin";

    public static IReadOnlyList<Skin> All { get; } = [new("plane", "plane", "Plane"), new("outline", "list", "List")];

    public static Skin Default => All[0];

    public static Skin Find(string? name) => All.FirstOrDefault(s => s.Name == name) ?? Default;

    /// <summary>
    /// Whether the page at a path, with no query, has a column: each skin and a repository's own, but not a task at
    /// full width. "/" only leads on to a skin.
    /// </summary>
    public static bool HasColumn(string path) => path.Length == 0 || All.Any(s => s.Address == path) || path.Split('/') is ["r", _];

    /// <summary>The name stored in this browser; null when there is none or storage cannot be read.</summary>
    public static async Task<string?> ChosenAsync(IJSRuntime script)
    {
        try
        {
            return await script.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException)
        {
            return null;
        }
    }

    public static async Task RememberAsync(IJSRuntime script, string name)
    {
        try
        {
            await script.InvokeVoidAsync("localStorage.setItem", StorageKey, name);
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException)
        {
        }
    }
}
