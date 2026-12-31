namespace Salon.UI.Components;

/// <summary>
/// Opens a node in the column for a link pressed in the bar's panel, which the bar hands down: it closes its panel in a
/// narrow window, and goes to a page with a column where this one has none. Null is for a link that goes to a page of
/// its own, where the bar has only its panel to close.
/// </summary>
public delegate void OpenNode(string? nodeId);
