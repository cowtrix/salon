using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Salon.UI.Components;

namespace Salon.UI.Tests;

internal static class ToolbarHelpers
{
    /// <summary>The one button that reads as said.</summary>
    public static IElement Button<T>(this IRenderedComponent<T> cut, string label)
        where T : IComponent => cut.FindAll("button").Single(b => b.TextContent == label);

    /// <summary>Declining asks first; this answers that it is meant.</summary>
    public static void Decline<T>(this IRenderedComponent<T> cut)
        where T : IComponent
    {
        cut.Button("Decline").Click();
        cut.Button("Decline").Click();
    }

    public static IEnumerable<string> Labels(this IRenderedComponent<Toolbar> cut) => cut.FindAll("button").Select(b => b.TextContent);
}
