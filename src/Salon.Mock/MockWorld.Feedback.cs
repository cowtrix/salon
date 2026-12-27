using Salon.Core;
using Salon.UI;

namespace Salon.Mock;

public sealed partial class MockWorld : IFeedback
{
    private const string FeedbackVersion = "1.4.0";

    private readonly List<Feedback> _feedback = [];
    private readonly List<long> _unreadFeedback = [];
    private readonly Dictionary<long, FeedbackPicture> _pictures = [];
    private long _lastFeedback;
    private Action? _feedbackChanged;

    event Action? IFeedback.Changed
    {
        add => _feedbackChanged += value;
        remove => _feedbackChanged -= value;
    }

    public Task<CommandOutcome> GiveAsync(FeedbackKind kind, string words, FeedbackPlace place, string? repository, byte[]? picture) =>
        MoveFeedback(FeedbackRules.Refusal(words) ?? (picture is null ? null : FeedbackRules.PictureRefusal(picture)), () =>
        {
            AddFeedback(kind, words, TimeSpan.Zero, repository, FeedbackRules.Clean(place), picture: picture);
            return null;
        });

    public Task<FeedbackPicture?> PictureAsync(long number)
    {
        lock (_gate)
        {
            return Task.FromResult(_pictures.GetValueOrDefault(number));
        }
    }

    public Task<CommandOutcome> RemovePictureAsync(long number) =>
        MoveFeedback(null, () =>
        {
            _pictures.Remove(number);
            return ChangeFeedback(number, piece => piece with { PictureType = null });
        });

    public Task<FeedbackListing> ListAsync()
    {
        lock (_gate)
        {
            return Task.FromResult(new FeedbackListing([.. _feedback], [.. _unreadFeedback]));
        }
    }

    public Task<CommandOutcome> EditAsync(long number, FeedbackKind kind, string words) =>
        MoveFeedback(FeedbackRules.Refusal(words), () => ChangeFeedback(number, piece => piece with { Kind = kind, Words = FeedbackRules.Clean(words) }));

    public Task<CommandOutcome> SetStateAsync(long number, FeedbackState state) =>
        MoveFeedback(FeedbackRules.Refusal(state), () => ChangeFeedback(number, piece => piece with { State = FeedbackRules.Clean(state) }));

    public Task<CommandOutcome> DeleteAsync(long number) =>
        MoveFeedback(null, () => _feedback.RemoveAll(p => p.Number == number) + _unreadFeedback.RemoveAll(n => n == number) > 0 ? null : NoFeedback(number));

    // The made-up machine names none.
    public Task<bool> NoneNamedAsync() => Task.FromResult(true);

    /// <summary>A piece given that long before the scene begins.</summary>
    internal void AddFeedback(FeedbackKind kind, string words, TimeSpan ago, string? repository = null, FeedbackPlace? place = null, FeedbackState? state = null,
        byte[]? picture = null)
    {
        lock (_gate)
        {
            var type = picture is null ? null : FeedbackRules.PictureType(picture);
            if (type is not null)
            {
                _pictures[_lastFeedback + 1] = new FeedbackPicture(type, picture!);
            }

            _feedback.Add(new Feedback
            {
                Number = ++_lastFeedback,
                Kind = kind,
                Words = FeedbackRules.Clean(words),
                At = Now - ago,
                Version = FeedbackVersion,
                Repository = repository,
                Place = place,
                State = state ?? FeedbackState.Open,
                PictureType = type,
            });
        }
    }

    internal void AddUnreadFeedback()
    {
        lock (_gate)
        {
            _unreadFeedback.Add(++_lastFeedback);
        }
    }

    private static string NoFeedback(long number) => $"There is no feedback {number}.";

    private string? ChangeFeedback(long number, Func<Feedback, Feedback> change)
    {
        var at = _feedback.FindIndex(p => p.Number == number);
        if (at < 0)
        {
            return NoFeedback(number);
        }

        _feedback[at] = change(_feedback[at]);
        return null;
    }

    private Task<CommandOutcome> MoveFeedback(string? refusal, Func<string?> move)
    {
        lock (_gate)
        {
            refusal ??= move();
        }

        if (refusal is not null)
        {
            return Task.FromResult(new CommandOutcome(false, refusal));
        }

        _feedbackChanged?.Invoke();
        return Task.FromResult(new CommandOutcome(true, ""));
    }
}
