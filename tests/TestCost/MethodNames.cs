using System.Text;
using System.Text.RegularExpressions;

namespace TestCost;

/// <summary>Turns a managed method as the runtime names it into the name its source has.</summary>
internal static partial class MethodNames
{
    /// <summary>
    /// The outermost declaring type, and the method a reader finds in it: an async method, an iterator, a lambda
    /// or a local function is named for the method that declares it.
    /// </summary>
    public static (string Type, string Method) Source(string runtimeName)
    {
        var name = Arity().Replace(Bare(runtimeName), "");

        // What the compiler made starts with '<', after the type that declared it.
        var made = CompilerMade().Match(name);
        if (made.Success)
        {
            var type = name[..made.Index];
            var source = Split(name[(made.Index + 1)..]).LastOrDefault(part => part.StartsWith('<') && !part.StartsWith("<>", StringComparison.Ordinal));
            return (Outermost(type), $"{type.Replace('+', '.')}.{(source is null ? "<>c" : Demangled(source))}");
        }

        var dot = name.EndsWith(".ctor", StringComparison.Ordinal) || name.EndsWith(".cctor", StringComparison.Ordinal)
            ? name.LastIndexOf("..", StringComparison.Ordinal)
            : name.LastIndexOf('.');
        return (Outermost(dot < 0 ? name : name[..dot]), name.Replace('+', '.'));
    }

    // Without the parameters and the type arguments.
    private static string Bare(string name)
    {
        var bare = new StringBuilder();
        var (angle, square) = (0, 0);
        foreach (var c in name)
        {
            angle += c == '<' ? 1 : c == '>' ? -1 : 0;
            if (c == '(' && angle == 0 && square == 0)
            {
                break;
            }

            if (c == '[')
            {
                square++;
            }
            else if (c == ']')
            {
                square--;
            }
            else if (square == 0)
            {
                bare.Append(c);
            }
        }

        return bare.ToString();
    }

    private static string Outermost(string type) => type.Split('+')[0];

    // At '+' and '.' outside angle brackets.
    private static List<string> Split(string names)
    {
        var parts = new List<string>();
        var (depth, start) = (0, 0);
        for (var i = 0; i < names.Length; i++)
        {
            depth += names[i] == '<' ? 1 : names[i] == '>' ? -1 : 0;
            if (depth == 0 && names[i] is '+' or '.')
            {
                parts.Add(names[start..i]);
                start = i + 1;
            }
        }

        parts.Add(names[start..]);
        return parts;
    }

    // <Run>d__3 is Run; <Run>b__0 is a lambda of Run; <Run>g__Next|3_0 is the local function Next of Run.
    private static string Demangled(string part)
    {
        if (!part.StartsWith('<'))
        {
            return part;
        }

        var (depth, close) = (0, 0);
        for (var i = 0; i < part.Length && close == 0; i++)
        {
            depth += part[i] == '<' ? 1 : part[i] == '>' ? -1 : 0;
            close = depth == 0 ? i : 0;
        }

        if (close == 0)
        {
            return part;
        }

        var (inner, rest) = (Demangled(part[1..close]), part[(close + 1)..]);
        return rest.StartsWith("b__", StringComparison.Ordinal) ? $"{inner} (lambda)"
            : rest.StartsWith("g__", StringComparison.Ordinal) ? $"{inner}.{rest[3..].Split('|')[0]}"
            : inner;
    }

    [GeneratedRegex(@"`\d+")]
    private static partial Regex Arity();

    [GeneratedRegex(@"[+.](?=<)")]
    private static partial Regex CompilerMade();
}
