using System.Net.Sockets;
using System.Text.Json;

namespace Salon.Engine;

/// <summary>
/// The credits Tavily reports as used and their limits, for the key and for its account. A figure that is null was
/// not in the answer, except that <paramref name="KeyUnlimited"/> says the answer was that the key has no limit.
/// </summary>
public sealed record SearchUsage(
    decimal? KeyUsage,
    decimal? KeyLimit,
    bool KeyUnlimited,
    decimal? PlanUsage,
    decimal? PlanLimit,
    decimal? PaygoUsage,
    decimal? PaygoLimit);

/// <summary>The figures, or the reason they could not be had.</summary>
public sealed record SearchUsageResult(SearchUsage? Usage, string? Refusal)
{
    public static SearchUsageResult Refused(string reason) => new(null, reason);
}

/// <summary>
/// Makes one GET, with <paramref name="key"/> as its bearer token, with no cookies, no proxy and no redirect
/// following.
/// </summary>
public interface ISearchUsageTransport
{
    Task<WebSearchResponse> GetAsync(Uri url, string key, CancellationToken cancellation);
}

/// <summary>The real transport: a handler per call.</summary>
public sealed class HttpSearchUsageTransport : ISearchUsageTransport
{
    public async Task<WebSearchResponse> GetAsync(Uri url, string key, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        return await SearchService.SendAsync(request, key, cancellation);
    }
}

/// <summary>Asks Tavily what a key and its account have used. The key goes to the one address here and into no result or refusal.</summary>
public sealed class SearchUsageReader(ISearchUsageTransport transport, TimeProvider time)
{
    private static readonly Uri Endpoint = new("https://api.tavily.com/usage");

    public async Task<SearchUsageResult> ReadAsync(string key, CancellationToken cancellation = default)
    {
        if (SearchService.KeyRefusal(key) is { } unsendable)
            return SearchUsageResult.Refused(unsendable);

        using var timeout = new CancellationTokenSource(SearchService.TimeLimit, time);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellation, timeout.Token);
        try
        {
            using var response = await transport.GetAsync(Endpoint, key, stop.Token);
            if (response.Status != 200)
                return SearchUsageResult.Refused($"The search service answered with status {response.Status}.");

            var body = await SearchService.ReadCappedAsync(response.Body, stop.Token);
            return body is null
                ? SearchUsageResult.Refused($"The search service's answer is over the size cap of {SearchService.MaxBytes} bytes; stopped.")
                : Read(body);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return SearchUsageResult.Refused($"Asking for the search usage took longer than {SearchService.TimeLimit.TotalSeconds:0} seconds and was stopped.");
        }
        // InvalidDataException is a compressed body that will not unpack.
        catch (Exception ex) when (ex is HttpRequestException or SocketException or IOException or InvalidDataException)
        {
            return SearchUsageResult.Refused($"Asking for the search usage failed: {ex.Message.Replace(key, "[key]", StringComparison.Ordinal)}");
        }
    }

    private static SearchUsageResult Read(byte[] body)
    {
        const string NotExpected = "The search service's answer is not the JSON expected: ";
        try
        {
            using var document = JsonDocument.Parse(body);
            var keyLimit = Find("key", "limit");
            var usage = new SearchUsage(
                Number(Find("key", "usage")),
                Number(keyLimit),
                keyLimit is { ValueKind: JsonValueKind.Null },
                Number(Find("account", "plan_usage")),
                Number(Find("account", "plan_limit")),
                Number(Find("account", "paygo_usage")),
                Number(Find("account", "paygo_limit")));
            return usage == new SearchUsage(null, null, false, null, null, null, null)
                ? SearchUsageResult.Refused(NotExpected + "it has none of the usage figures.")
                : new SearchUsageResult(usage, null);

            JsonElement? Find(string group, string name) =>
                document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(group, out var figures)
                && figures.ValueKind == JsonValueKind.Object
                && figures.TryGetProperty(name, out var value)
                    ? value
                    : null;
        }
        // GetDecimal throws InvalidOperationException for what is no number and FormatException for one too large.
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return SearchUsageResult.Refused(NotExpected + "it could not be read.");
        }

        static decimal? Number(JsonElement? figure) =>
            figure is { ValueKind: not JsonValueKind.Null } value ? value.GetDecimal() : null;
    }
}
