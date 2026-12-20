using System.Security.Cryptography;

namespace Salon.Engine;

/// <summary>
/// A value that stays the same while a log only grows and changes when the log is replaced by another: a hash of its
/// first line. Empty until that line is complete.
/// </summary>
internal static class LogIdentity
{
    private const int Limit = 65_536;

    /// <param name="log">The log from its start.</param>
    public static string Of(ReadOnlySpan<byte> log)
    {
        var head = log[..Math.Min(log.Length, Limit)];
        var end = head.IndexOf((byte)'\n');
        return end < 0 && head.Length < Limit ? "" : Convert.ToHexString(SHA256.HashData(end < 0 ? head : head[..end]));
    }

    public static string OfFile(string path)
    {
        var buffer = new byte[Limit];
        int length;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            length = stream.ReadAtLeast(buffer, Limit, throwOnEndOfStream: false);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return "";
        }

        return Of(buffer.AsSpan(0, length));
    }
}
