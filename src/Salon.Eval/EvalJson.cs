using System.Text.Json;
using System.Text.Json.Serialization;

namespace Salon.Eval;

/// <summary>How results are written, in the files of runs and in the baseline.</summary>
internal static class EvalJson
{
    public static readonly JsonSerializerOptions Line = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static readonly JsonSerializerOptions Indented = new(Line) { WriteIndented = true, NewLine = "\n" };
}
