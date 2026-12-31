namespace Salon.UI.World.Widgets;

/// <summary>What a widget's component may ask to have done: answer with an option's id or with text. Gives back why it was refused, or null.</summary>
public delegate Task<string?> AnswerWidget(string? option, string? text);

/// <summary>
/// Given to an answered or ended item that is drawn as one line: whether the whole of it shows beneath the line, and
/// what a press on the line does. A component that draws through <c>PendingItem</c> takes it from there.
/// </summary>
public sealed record EndedLine(bool Open, Microsoft.AspNetCore.Components.EventCallback Press);

/// <summary>Scrolls a conversation to one of its messages and gives it the focus.</summary>
public delegate Task ShowMessage(string item);

/// <summary>
/// For a view that sends its item's move itself: sends it, and where it says it was done the focus goes on as after an
/// answer to the item. A refused move leaves the focus where it is.
/// </summary>
public delegate Task SendFromItem(string item, Func<Task<bool>> send);

/// <summary>A change to that plan is being decided on its item here, so that what hosts the conversation can show the answer.</summary>
public delegate void ChangeDecided(string repository, Salon.Core.Address plan);

/// <summary>
/// Which component draws the widget of which tool. A component is given <c>Item</c>, <c>CanAnswer</c>,
/// <c>Answer</c>, <c>Expanded</c> and <c>OnExpand</c>, and reaches no feed and no command itself; the views of
/// <c>ask</c> and <c>choose</c> take <c>CanWithdraw</c> and <c>CanFollowUp</c> too. A tool with no row is drawn
/// as its name and arguments.
/// </summary>
public sealed class WidgetTable
{
    private readonly Dictionary<string, Type> _rows = new(StringComparer.Ordinal);

    public static WidgetTable Default { get; } = new WidgetTable().With<AskView>(global::Salon.UI.Widgets.Ask).With<ChooseView>(global::Salon.UI.Widgets.Choose).With<ProposalView>(global::Salon.UI.Widgets.Propose).With<EscalationView>(global::Salon.UI.Widgets.PassUp).With<PassedView>(global::Salon.UI.Widgets.Passed).With<ChangeItemView>(global::Salon.UI.Widgets.Change).With<HandoverView>(global::Salon.UI.Widgets.HandOver);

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
