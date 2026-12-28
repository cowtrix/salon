using Salon.Providers;
using Salon.Providers.ClaudeCode;

namespace Salon.Providers.ClaudeCode.Tests;

public sealed class TokenFileTests
{
    [Fact]
    public async Task A_start_that_fails_after_the_token_is_written_leaves_no_folder_of_it()
    {
        var token = $"token-{Guid.NewGuid():N}";
        var tools = new FailingTools(token);
        var request = Requests.Author() with { Tools = tools, ToolEndpoint = new ToolEndpoint(new Uri("http://127.0.0.1:5999/mcp"), token) };
        // It fails before the executable is reached: no process is started, so this is in the first tier.
        ClaudeCodeProvider provider = new(TimeProvider.System, "no-such-claude");

        await Assert.ThrowsAsync<NotSupportedException>(async () =>
        {
            await foreach (var _ in provider.RunStepAsync(request, CancellationToken.None))
            {
            }
        });

        Assert.False(Directory.Exists(Assert.IsType<string>(tools.TokenFolder)));
    }

    /// <summary>Fails when the command line asks for the tools' names, having noted the folder that holds the token by then.</summary>
    private sealed class FailingTools(string token) : IStepTools
    {
        public string? TokenFolder { get; private set; }

        public IReadOnlyList<string> Names
        {
            get
            {
                TokenFolder = Directory.GetDirectories(Path.GetTempPath(), "salon-mcp-*").Single(HoldsToken);
                throw new NotSupportedException();
            }
        }

        public Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        private bool HoldsToken(string folder)
        {
            try
            {
                return File.ReadAllText(Path.Combine(folder, "mcp.json")).Contains(token, StringComparison.Ordinal);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Another run's folder, on its way in or out.
                return false;
            }
        }
    }
}
