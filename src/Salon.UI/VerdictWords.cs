using Salon.Core;

namespace Salon.UI;

/// <summary>How a drawn report says the verdict an agent gave: its word, the icon and the colour of the state it stands for.</summary>
public static class VerdictWords
{
    public static (string Word, string Icon, string Css) Of(ReportVerdict verdict) => verdict switch
    {
        ReportVerdict.Done => ("Done", "circle-check", "passed"),
        ReportVerdict.PartlyDone => ("Partly done", "circle-dashed-check", "escalated"),
        _ => ("Needs you", "hand", "awaiting"),
    };
}
