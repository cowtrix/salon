using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>The page's feedback, kept in the machine's store with the version of the build that serves the page.</summary>
internal sealed class PageFeedback(FeedbackStore store, PageBuild build, FeedbackStanding standing) : IFeedback
{
    public event Action? Changed;

    public Task<CommandOutcome> GiveAsync(FeedbackKind kind, string words, FeedbackPlace place, string? repository, byte[]? picture) => MoveAsync(() =>
        store.Add(new FeedbackDraft(kind, words, build.Label)
        {
            Repository = repository,
            Place = place,
            Picture = picture,
        }));

    public Task<FeedbackPicture?> PictureAsync(long number) => Task.Run(() =>
    {
        try
        {
            return store.Picture(number);
        }
        catch (FeedbackException)
        {
            return null;
        }
    });

    public Task<CommandOutcome> RemovePictureAsync(long number) => MoveAsync(() => store.RemovePicture(number));

    public Task<FeedbackListing> ListAsync() => Task.Run(() =>
    {
        try
        {
            return standing.Of(store.ReadAll());
        }
        catch (FeedbackException e)
        {
            return new FeedbackListing([], []) { Problem = e.Message };
        }
    });

    public Task<CommandOutcome> EditAsync(long number, FeedbackKind kind, string words) => MoveAsync(() => store.Edit(number, kind, words));

    public Task<CommandOutcome> SetStateAsync(long number, FeedbackState state) => MoveAsync(() => store.SetState(number, state));

    public Task<CommandOutcome> DeleteAsync(long number) => MoveAsync(() => store.Delete(number));

    public Task<bool> NoneNamedAsync() => Task.Run(() =>
    {
        try
        {
            return store.ReadingRepository() is null;
        }
        catch (FeedbackException)
        {
            return false;
        }
    });

    // Off the page's circuit: the store may wait for its lock.
    private Task<CommandOutcome> MoveAsync(Action move) => Task.Run(() =>
    {
        try
        {
            move();
        }
        catch (FeedbackException e)
        {
            return new CommandOutcome(false, e.Message);
        }

        Changed?.Invoke();
        return new CommandOutcome(true, "");
    });
}
