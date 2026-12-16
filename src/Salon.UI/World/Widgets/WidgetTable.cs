namespace Salon.UI.World.Widgets;

/// <summary>What a widget's component may ask to have done: answer with an option's id or with text. Gives back why it was refused, or null.</summary>
public delegate Task<string?> AnswerWidget(string? option, string? text);

/// <summary>
/// Which component draws the widget of which tool. A component is given <c>Item</c>, <c>CanAnswer</c>,
/// <c>Answer</c>, <c>Expanded</c> and <c>OnExpand</c>, and reaches no feed and no command itself; the views of
/// <c>ask</c> and <c>choose</c> take <c>CanWithdraw</c> and <c>CanFollowUp</c> too. A tool with no row is drawn
/// as its name and arguments.
/// </summary>
public sealed class WidgetTable
{
    private readonly Dictionary<string, Type> _rows = new(StringComparer.Ordinal);

    public static WidgetTable Default { get; } = new WidgetTable().With<AskView>(global::Salon.UI.Widgets.Ask).With<ChooseView>(global::Salon.UI.Widgets.Choose).With<ProposalView>(global::Salon.UI.Widgets.Propose).With<EscalationView>(global::Salon.UI.Widgets.PassUp);

    public WidgetTable With<TComponent>(string tool)
        where TComponent : Microsoft.AspNetCore.Components.IComponent
    {
        var table = new WidgetTable();
        foreach (var (name, type) in _rows)
        {
            table._rows[name] = type;
        }

        table._rows[tool] = typeof(TComponent);
        return table;
    }

    public Type For(string tool) => _rows.GetValueOrDefault(tool, typeof(OtherView));
}
