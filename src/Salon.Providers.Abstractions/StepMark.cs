namespace Salon.Providers;

/// <summary>
/// The variable salon sets in the environment of every process it starts for an agent: the agent's harness, and with it
/// any shell of the agent's, and the commands salon runs for a step. What only the person may do is refused where it is set.
/// </summary>
public static class StepMark
{
    public const string Variable = "SALON_STEP";

    public const string Value = "1";

    /// <param name="variable">Reads a variable of the environment; null or empty where it is not set.</param>
    public static bool Marked(Func<string, string?> variable) => !string.IsNullOrEmpty(variable(Variable));
}
