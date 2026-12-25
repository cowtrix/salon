using System.Text.Json;
using Microsoft.JSInterop;
using Salon.Core;

namespace Salon.UI;

/// <summary>
/// What is typed in the command bar and not sent, as the browser's storage holds it over a reload. The bar's script
/// writes the box's words there too, under the key on the box, so that words the server never heard are kept.
/// </summary>
internal sealed class BarStore(IJSRuntime script)
{
    public const string Line = "salon bar line";

    // What storage was last given under each key: empty where it was removed, null where the browser could not be told.
    private readonly Dictionary<string, string?> _written = new(StringComparer.Ordinal);

    public static string Held(RepositoryView repository) => $"salon bar held {repository.Key} {repository.Checkout}";

    public static string Question(RepositoryView repository) => $"salon bar question {repository.Key} {repository.Checkout}";

    public static string QuestionText(RepositoryView repository) => $"salon bar question text {repository.Key} {repository.Checkout}";

    /// <summary>Whether this session has had something of its own under a key, which a late read must not replace.</summary>
    public bool Touched(string key) => _written.ContainsKey(key);

    /// <summary>Takes what storage held as what it holds.</summary>
    public void Took(string key, string text) => _written[key] = text;

    public static string Subject(QuestionDraft question) => JsonSerializer.Serialize(new Subjected(question.About, question.Source, question.From));

    /// <summary>The question stored as a subject and its words; null where it cannot be read or is of another shape.</summary>
    public static QuestionDraft? Read(string subject, string words, RepositoryView repository)
    {
        try
        {
            return JsonSerializer.Deserialize<Subjected>(subject) is { Source: { } source, About: { Plan: { Prefix: not null, Kind: not null }, Gate: not null, Commit: not null } about } read
                && about.Repository == repository.Key && about.Checkout == repository.Checkout
                ? new QuestionDraft(about, source, read.From) { Text = words }
                : null;
        }
        catch (Exception e) when (e is JsonException or NotSupportedException or ArgumentException or FormatException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Makes storage hold these texts, and none of the others it was given before.</summary>
    public void Write(IReadOnlyDictionary<string, string> texts)
    {
        foreach (var key in _written.Where(one => one.Value != "" && !texts.ContainsKey(one.Key)).Select(one => one.Key).ToList())
        {
            _ = PutAsync(key, "");
        }

        foreach (var (key, text) in texts)
        {
            if (!_written.TryGetValue(key, out var was) || was != text)
            {
                _ = PutAsync(key, text);
            }
        }
    }

    public async Task<string?> ReadAsync(string key)
    {
        try
        {
            return await script.InvokeAsync<string?>("localStorage.getItem", key);
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException or InvalidOperationException or OperationCanceledException)
        {
            return null;
        }
    }

    // The call is made before the first await, so that it goes to the browser ahead of anything done after this.
    private async Task PutAsync(string key, string text)
    {
        _written[key] = text;
        try
        {
            await (text.Length == 0 ? script.InvokeVoidAsync("localStorage.removeItem", key) : script.InvokeVoidAsync("localStorage.setItem", key, text));
        }
        catch (Exception e) when (e is JSException or JSDisconnectedException or InvalidOperationException or OperationCanceledException)
        {
            _written[key] = null;
        }
    }

    private sealed record Subjected(QuoteReference About, string Source, string? From);
}
