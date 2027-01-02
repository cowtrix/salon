namespace Salon.Core;

/// <summary>When what stopped at the provider's usage limit may be tried again, for a task and a conversation alike.</summary>
public static class LimitRetry
{
    /// <summary>
    /// The pause after a stop whose named reset was not after it. Without it, a provider that keeps naming a time gone by
    /// would have the work run over and over.
    /// </summary>
    public static readonly TimeSpan PastReset = TimeSpan.FromMinutes(5);

    /// <summary>The pause after a stop that named no reset.</summary>
    public static readonly TimeSpan UnknownReset = TimeSpan.FromMinutes(15);

    /// <param name="stopped">When the stop was recorded.</param>
    /// <param name="reset">When the provider said it may be used again; null where it did not say.</param>
    public static DateTimeOffset At(DateTimeOffset stopped, DateTimeOffset? reset) => reset switch
    {
        null => stopped + UnknownReset,
        { } named when named > stopped => named,
        _ => stopped + PastReset,
    };
}
