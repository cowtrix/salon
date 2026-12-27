using Salon.Core;

namespace Salon.UI;

/// <summary>Where the page's feedback is kept. A server with nowhere to keep it registers none, and the page then offers none.</summary>
public interface IFeedback
{
    /// <summary>Raised on any thread once a piece was given, changed or deleted through this server.</summary>
    event Action? Changed;

    /// <param name="place">Where the person was, with what they removed left out.</param>
    /// <param name="repository">The repository open when it is given, or null.</param>
    /// <param name="picture">The attached picture's bytes, or null.</param>
    Task<CommandOutcome> GiveAsync(FeedbackKind kind, string words, FeedbackPlace place, string? repository, byte[]? picture);

    /// <summary>A piece's picture; null where it has none or it cannot be read.</summary>
    Task<FeedbackPicture?> PictureAsync(long number);

    Task<CommandOutcome> RemovePictureAsync(long number);

    /// <summary>A list that fails says why in its <see cref="FeedbackListing.Problem"/>.</summary>
    Task<FeedbackListing> ListAsync();

    Task<CommandOutcome> EditAsync(long number, FeedbackKind kind, string words);

    Task<CommandOutcome> SetStateAsync(long number, FeedbackState state);

    Task<CommandOutcome> DeleteAsync(long number);

    /// <summary>Whether no repository is named whose agents read feedback. False also where that cannot be told.</summary>
    Task<bool> NoneNamedAsync();
}

public static class FeedbackListPlace
{
    public const string Address = "feedback";

    /// <summary>Where the server answers with a piece's picture. Relative, as salon may be served under a path.</summary>
    public const string PictureRoute = Address + "/{number:long}/picture";

    public static string Picture(long number) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{Address}/{number}/picture");
}
