namespace Salon.Core;

/// <summary>
/// A line that salon words itself to tell an agent what happened, in the form that Part 3 of
/// <c>docs/salon/styles/language.md</c> gives. Only a member here makes one, and <c>StatusLineTests</c> calls each.
/// </summary>
public sealed partial class StatusLine
{
    private StatusLine(string text) => Text = text;

    public string Text { get; }

    /// <param name="approved">Whether the person approved the proposal in the same act, so that the line says so.</param>
    public static StatusLine ProposalStarted(string proposal, string task, bool approved) =>
        new($"{proposal}{(approved ? " Approved." : "")} Started as: {task}");
}
