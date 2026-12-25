using System.Text;

namespace Salon.Core;

/// <summary>The paths a git difference names, as git writes them.</summary>
public static class GitPath
{
    /// <summary>
    /// A path as git writes it in a difference's names. Git quotes a path that holds a quotation mark, a backslash, a
    /// control character or a letter outside ASCII, and escapes those in C style, with the bytes of a character as
    /// octal escapes of its UTF-8. A path without quotes is returned as it is, backslashes included, apart from the
    /// tab git puts after a path with spaces.
    /// </summary>
    public static string Unquoted(string text)
    {
        var value = text.TrimEnd('\t');
        if (value.Length < 2 || value[0] != '"' || value[^1] != '"')
        {
            return value;
        }

        var end = value.Length - 1;
        var result = new StringBuilder();
        var bytes = new List<byte>();
        for (var i = 1; i < end; i++)
        {
            var c = value[i];
            if (c == '\\' && i + 3 < end && IsOctal(value, i + 1))
            {
                bytes.Add((byte)((value[i + 1] - '0') << 6 | (value[i + 2] - '0') << 3 | (value[i + 3] - '0')));
                i += 3;
                continue;
            }

            if (c == '\\' && i + 1 < end && Simple(value[i + 1]) is { } escaped)
            {
                Flush();
                result.Append(escaped);
                i++;
                continue;
            }

            Flush();
            result.Append(c);
        }

        Flush();
        return result.ToString();

        void Flush()
        {
            if (bytes.Count > 0)
            {
                result.Append(Encoding.UTF8.GetString([.. bytes]));
                bytes.Clear();
            }
        }
    }

    private static bool IsOctal(string value, int at) =>
        value[at] is >= '0' and <= '7' && value[at + 1] is >= '0' and <= '7' && value[at + 2] is >= '0' and <= '7';

    private static char? Simple(char escape) => escape switch
    {
        '"' => '"',
        '\\' => '\\',
        't' => '\t',
        'n' => '\n',
        'r' => '\r',
        'a' => '\a',
        'b' => '\b',
        'f' => '\f',
        'v' => '\v',
        _ => null,
    };
}
