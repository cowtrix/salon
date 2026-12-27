namespace Salon.UI;

/// <summary>
/// A made-up world that asks to be shown as to a paired device. It is how <c>serve --mock</c> says so where its caller
/// passes nothing for it, and can go once <c>BuildShown</c>'s third argument is passed there.
/// </summary>
public interface IShownPaired
{
    bool Paired { get; }
}
