using Salon.Core;

namespace Salon.UI;

/// <summary>How a drawn report says the verdict an agent gave: its word, the icon and the colour of the state it stands for.</summary>
public static class VerdictWords
{
    public static (string Word, string Icon, string Css) Of(ReportVerdict verdict) => Of(verdict switch
    {
        ReportVerdict.Done => Judgement.Done,
        ReportVerdict.PartlyDone => Judgement.PartlyDone,
        _ => Judgement.NeedsYou,
    });

    public static (string Word, string Icon, string Css) Of(Judgement judgement) => judgement switch
    {
        Judgement.Done => ("Done", "circle-check", "passed"),
        Judgement.PartlyDone => ("Partly done", "circle-dashed-check", "escalated"),
        Judgement.NeedsYou => ("Needs you", "hand", "awaiting"),
        Judgement.NoVerdict => ("No verdict", "circle-dashed", "waiting"),
        Judgement.Asked => ("Asked", "circle-help", "awaiting"),
        Judgement.Passed => ("Passed", "circle-check", "passed"),
        _ => ("Failed", "circle-x", "failed"),
    };
}
