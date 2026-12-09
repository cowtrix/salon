using System.Text.Json.Serialization;

namespace Salon.Eval;

/// <summary>
/// What every case file holds. Each kind of case is a record derived from this one, whose properties are the further
/// ones its files give; <see cref="CaseReader"/> is told of it by name.
/// </summary>
public abstract record EvalCase
{
    /// <summary>The file's path from the folder of the cases, with <c>/</c> and without <see cref="CaseReader.Ending"/>.</summary>
    [JsonIgnore]
    public string Name { get; init; } = "";

    /// <summary>The mark of the case file and of everything it <see cref="Uses"/>.</summary>
    [JsonIgnore]
    public string Mark { get; init; } = "";

    public required string Kind { get; init; }

    /// <summary>The case's limit: the most weighted tokens a right answer may use and still pass.</summary>
    public required long Tokens { get; init; }

    /// <summary>Files and folders the case is made of besides its own file, as paths from that file's folder.</summary>
    public IReadOnlyList<string> Uses { get; init; } = [];
}
