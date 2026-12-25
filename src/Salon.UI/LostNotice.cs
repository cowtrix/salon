using Microsoft.JSInterop;

namespace Salon.UI;

/// <summary>What the notice of a lost connection, `lost.js`, asks of the server before it closes.</summary>
public static class LostNotice
{
    /// <summary>Its answer comes after everything the server drew before it was asked.</summary>
    [JSInvokable("Salon.Heard")]
    public static void Heard()
    {
    }
}
