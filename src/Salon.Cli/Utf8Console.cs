using System.Text;

namespace Salon.Install;

/// <summary>Has what this process writes be UTF-8, whatever code page it was started under. Shared with the launcher.</summary>
internal static class Utf8Console
{
    /// <summary>
    /// A stream that is piped or sent to a file is written without touching the console. One the console shows needs the
    /// console's code page changed, which outlasts the process, so disposing puts it back.
    /// </summary>
    public static IDisposable Use()
    {
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        var restore = new Restore();
        if (!Console.IsOutputRedirected || !Console.IsErrorRedirected)
        {
            try
            {
                var before = Console.OutputEncoding;
                Console.OutputEncoding = utf8;
                restore.Before = before;
            }
            catch (IOException)
            {
                // There is no console to change.
            }
        }

        if (Console.IsOutputRedirected)
        {
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), utf8) { AutoFlush = true });
        }

        if (Console.IsErrorRedirected)
        {
            Console.SetError(new StreamWriter(Console.OpenStandardError(), utf8) { AutoFlush = true });
        }

        return restore;
    }

    private sealed class Restore : IDisposable
    {
        public Encoding? Before { get; set; }

        public void Dispose()
        {
            if (Before is null)
            {
                return;
            }

            try
            {
                Console.OutputEncoding = Before;
            }
            catch (IOException)
            {
                // The console was left while the command ran.
            }
        }
    }
}
