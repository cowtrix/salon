namespace Salon.UI;

/// <summary>What a paired device's page needs to have notices of what waits sent to that device.</summary>
public interface IPhoneNotices
{
    /// <summary>The key a browser subscribes with; null where the server cannot read its keys.</summary>
    string? Key();

    /// <summary>Keeps the browser's subscription for this device. False where it was not kept.</summary>
    bool Subscribe(string endpoint, string p256dh, string auth);
}
