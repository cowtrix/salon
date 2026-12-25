using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Salon.Engine;

/// <summary>A device that signed in with a pairing code.</summary>
/// <param name="Used">When it was last recorded as used, which lags its last use by up to <see cref="Reach.UseRecordedEvery"/>.</param>
public sealed record ReachDevice(string Id, DateTimeOffset Paired, DateTimeOffset Used);

/// <summary>A device as its code paired it. <paramref name="Secret"/> is what it shows from then on, and is kept nowhere.</summary>
public sealed record PairedDevice(ReachDevice Device, string Secret);

public sealed class ReachException(string message) : Exception(message);

/// <summary>
/// Whether salon is reached from away and by which devices, kept in one file in salon's data folder. Every call reads the
/// file again, so what one process changes holds for the others at once. The file holds a code and a device's secret as
/// hashes only. A device's push subscription is in it as the browser gave it, with its authentication secret.
/// </summary>
public sealed class Reach(string dataFolder, TimeProvider time)
{
    /// <summary>The port a proxy points the outside address at.</summary>
    public const int Port = 5142;

    public const string FileName = "reach.json";

    public static readonly TimeSpan CodeLife = TimeSpan.FromMinutes(10);
    public const int CodeTries = 5;
    public static readonly TimeSpan IdleLife = TimeSpan.FromDays(30);

    /// <summary>A device may ask every few seconds, so its use is not written at each one.</summary>
    public static readonly TimeSpan UseRecordedEvery = TimeSpan.FromHours(1);

    // No I, L, O or U: a person reads the code off one screen and types it on another. 12 of these are 60 bits, too many
    // to try against the hash in the file while the code lives.
    private const string CodeLetters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const int CodeLength = 12;

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);

    public string FilePath { get; } = Path.Combine(dataFolder, FileName);

    /// <summary>The outside host name, or null while reach is off.</summary>
    public string? Host() => Read().Host;

    /// <summary>Turns reach on for an <c>https://</c> address, and returns its host name in the form it is kept in.</summary>
    public string On(string address)
    {
        var host = HostOf(address);
        return Change(document => (document with { Host = host }, host));
    }

    /// <summary>Turns reach off and ends a live code. The paired devices are kept for the next time it is on.</summary>
    public void Off() => Change(document => (document with { Host = null, Code = null }, true));

    /// <summary>A new pairing code, which replaces any that is live.</summary>
    public string Pair()
    {
        var code = RandomNumberGenerator.GetString(CodeLetters, CodeLength);
        return Change(document => document.Host is null
            ? throw new ReachException("Reach is off, so no device can be paired. Turn it on first: salon reach on https://<name>")
            : (document with { Code = new PairingCode(Hash(code), time.GetUtcNow() + CodeLife, 0) },
                string.Join('-', code.Chunk(4).Select(four => new string(four)))));
    }

    /// <summary>The devices that are signed in, also while reach is off.</summary>
    public IReadOnlyList<ReachDevice> Devices() => [.. Read().Devices.Where(SignedIn).Select(Shown)];

    /// <summary>Signs a device out. False when no signed-in device has that id.</summary>
    public bool Forget(string id) => Change(document =>
    {
        var kept = document.Devices.Where(device => device.Id != id).ToList();
        return (document with { Devices = kept }, kept.Count < document.Devices.Count);
    });

    /// <summary>
    /// Keeps a signed-in device's push subscription, in place of any it had. False when no signed-in device has that id.
    /// </summary>
    public bool Subscribe(string id, PushSubscription subscription)
    {
        if (WebPush.Fault(subscription) is { } fault)
        {
            throw new ReachException($"The push subscription is refused: {fault}");
        }

        return Change(document =>
        {
            if (document.Devices.All(device => device.Id != id))
            {
                return (document, false);
            }

            // A phone paired anew gives the endpoint its old device has. Left there, it would be sent each message twice,
            // and still be sent them after the new device was forgotten.
            var devices = document.Devices.Select(device =>
                device.Id == id ? device with { Push = subscription }
                : device.Push?.Endpoint == subscription.Endpoint ? device with { Push = null }
                : device);
            return (document with { Devices = [.. devices] }, true);
        });
    }

    /// <summary>The devices to send a message to now, each with its subscription: none while reach is off.</summary>
    internal IReadOnlyList<(string Device, PushSubscription Subscription)> Subscriptions()
    {
        var document = Read();
        return document.Host is null
            ? []
            : [.. document.Devices.Where(device => device.Push is not null && SignedIn(device)).Select(device => (device.Id, device.Push!))];
    }

    /// <summary>Drops a subscription that its push service says is gone, unless the device has since taken another.</summary>
    internal void Drop(string id, PushSubscription gone) => Change(document => (document with
    {
        Devices = [.. document.Devices.Select(device => device.Id == id && device.Push == gone ? device with { Push = null } : device)],
    }, true));

    /// <summary>
    /// Pairs a device with the code a person typed, as one change, so that a code pairs one device and guesses made at
    /// once are each counted. Null when the code is wrong, used, expired or has had its wrong tries, or reach is off.
    /// </summary>
    public PairedDevice? Take(string typed) => Change<PairedDevice?>(document =>
    {
        var now = time.GetUtcNow();
        if (document is not { Host: not null, Code: { } code } || now >= code.Expires || code.Wrong >= CodeTries)
        {
            return (document, null);
        }

        if (!Same(code.Hash, Hash(Typed(typed))))
        {
            var wrong = code.Wrong + 1;
            return (document with { Code = wrong < CodeTries ? code with { Wrong = wrong } : null }, null);
        }

        string id;
        do
        {
            id = RandomNumberGenerator.GetHexString(6, lowercase: true);
        }
        while (document.Devices.Any(device => device.Id == id));

        var secret = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var added = new Device(id, Hash(secret), now, now, null);
        return (document with { Code = null, Devices = [.. document.Devices, added] }, new PairedDevice(Shown(added), secret));
    });

    /// <summary>As <see cref="Recognise"/>, but records no use.</summary>
    public ReachDevice? Find(string secret) => Of(Read(), Hash(secret)) is { } found ? Shown(found) : null;

    /// <summary>
    /// The device that has this secret, whose use is then recorded. Null when no device has it, the device was forgotten or
    /// went unused for <see cref="IdleLife"/>, or reach is off.
    /// </summary>
    public ReachDevice? Recognise(string secret)
    {
        var hash = Hash(secret);

        bool Due(Device device) => time.GetUtcNow() - device.Used >= UseRecordedEvery;

        if (Of(Read(), hash) is not { } found)
        {
            return null;
        }

        if (!Due(found))
        {
            return Shown(found);
        }

        // Read again under the lock: it may have been forgotten since.
        return Change<ReachDevice?>(document =>
        {
            if (Of(document, hash) is not { } device)
            {
                return (document, null);
            }

            var used = Due(device) ? device with { Used = time.GetUtcNow() } : device;
            return (document with { Devices = [.. document.Devices.Select(d => d.Id == used.Id ? used : d)] }, Shown(used));
        });
    }

    private bool SignedIn(Device device) => time.GetUtcNow() - device.Used < IdleLife;

    private Device? Of(Document document, string hash) =>
        document.Host is null ? null : document.Devices.FirstOrDefault(device => Same(device.Hash, hash) && SignedIn(device));

    private static ReachDevice Shown(Device device) => new(device.Id, device.Paired, device.Used);

    /// <summary>The host name of an <c>https://</c> address that gives nothing else, in lower case.</summary>
    private static string HostOf(string address)
    {
        ReachException Refused(string why) =>
            new($"'{address}' {why}. Give https:// and a host name, such as https://laptop.tail1234.ts.net");

        const string Scheme = "https://";
        if (!address.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase))
        {
            throw Refused("does not start with https://");
        }

        var rest = address[Scheme.Length..];
        // The slash a browser puts after an address it shows names no path.
        if (rest.EndsWith('/'))
        {
            rest = rest[..^1];
        }

        if (rest.Contains('@'))
        {
            throw Refused("has a user name");
        }

        if (rest.Contains('?') || rest.Contains('#'))
        {
            throw Refused("has a query or a fragment");
        }

        if (rest.Contains('/'))
        {
            throw Refused("has a path");
        }

        if (rest.StartsWith('['))
        {
            throw Refused("is an IP address");
        }

        if (rest.Contains(':'))
        {
            throw Refused("has a port");
        }

        // Checked before the case is lowered: some letters outside ASCII lower into it.
        if (!rest.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.'))
        {
            throw Refused("is not a host name");
        }

        var host = rest.ToLowerInvariant();
        if (host.EndsWith('.'))
        {
            host = host[..^1];
        }

        var labels = host.Split('.');
        if (host.Length > 253 || labels.Any(label => label.Length is 0 or > 63 || label[0] == '-' || label[^1] == '-'))
        {
            throw Refused("is not a host name");
        }

        if (labels[^1] == "localhost")
        {
            throw Refused("is this machine itself, which no phone reaches");
        }

        // A browser reads a name whose last part is a number, decimal or 0x, as an IPv4 address: 127.1, 0x7f000001.
        if (labels[^1].All(char.IsAsciiDigit) || labels[^1].StartsWith("0x", StringComparison.Ordinal))
        {
            throw Refused("is an IP address");
        }

        return host;
    }

    /// <summary>A code as it was made, from what a person typed: any case, with or without the dashes.</summary>
    private static string Typed(string code) => new([.. code.ToUpperInvariant()
        .Where(c => c != '-' && !char.IsWhiteSpace(c))
        .Select(c => c switch { 'O' => '0', 'I' or 'L' => '1', _ => c })]);

    private static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private static bool Same(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));

    /// <summary>What the file holds: reach off and no device where there is no file.</summary>
    private Document Read()
    {
        string text;
        try
        {
            // Another process may be replacing the file at this moment.
            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            text = reader.ReadToEnd();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return new Document(null, null, []);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ReachException($"Reach's file at {FilePath} could not be read: {e.Message}");
        }

        return Parse(text);
    }

    private Document Parse(string text)
    {
        Document? document;
        try
        {
            document = JsonSerializer.Deserialize<Document>(text, Json);
        }
        catch (JsonException e)
        {
            throw Unreadable(e.Message);
        }

        if (document?.Devices is not { } devices)
        {
            throw Unreadable("it has no \"devices\".");
        }

        if (document.Host is "")
        {
            throw Unreadable("its host is empty.");
        }

        if (devices.Any(device => device is not { Id.Length: > 0, Hash.Length: > 0 } || device.Used == default))
        {
            throw Unreadable("a device lacks its id, hash or time of use.");
        }

        if (document.Code is { } code && (code.Hash is not { Length: > 0 } || code.Expires == default))
        {
            throw Unreadable("its code lacks a hash or a time it expires.");
        }

        return document;
    }

    private ReachException Unreadable(string why) =>
        new($"Reach's file at {FilePath} is not valid: {why} Mend the file, or delete it: reach is then off and no device is paired.");

    /// <summary>Reads, changes and writes the file while no one else can. A change that leaves it as it was writes nothing.</summary>
    private T Change<T>(Func<Document, (Document Changed, T Result)> change)
    {
        Directory.CreateDirectory(dataFolder);
        using var held = Hold();
        var read = Read();
        // A device that was signed out leaves the file with the next change.
        var document = read with { Devices = [.. read.Devices.Where(SignedIn)] };
        var (changed, result) = change(document);
        if (JsonSerializer.Serialize(changed, Json) != JsonSerializer.Serialize(document, Json))
        {
            Write(changed);
        }

        return result;
    }

    private FileStream Hold()
    {
        var path = Path.Combine(dataFolder, "reach.lock");
        for (var waited = TimeSpan.Zero; ; waited += TimeSpan.FromMilliseconds(50))
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited < LockWait)
            {
                Thread.Sleep(50);
            }
            catch (IOException)
            {
                throw new ReachException($"Another salon is changing reach's file at {FilePath}. Try again.");
            }
            catch (UnauthorizedAccessException e)
            {
                throw new ReachException($"Reach's file at {FilePath} cannot be changed: {e.Message}");
            }
        }
    }

    private void Write(Document document)
    {
        var pending = FilePath + "." + Guid.NewGuid().ToString("N")[..12];
        try
        {
            File.WriteAllText(pending, JsonSerializer.Serialize(document, Json) + "\n");
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(pending, FilePath, overwrite: true);
                    return;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < 40)
                {
                    // A reader has the file open for a moment.
                    Thread.Sleep(50);
                }
            }
        }
        finally
        {
            File.Delete(pending);
        }
    }

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    private sealed record Document(string? Host, PairingCode? Code, List<Device> Devices);

    private sealed record PairingCode(string Hash, DateTimeOffset Expires, int Wrong);

    private sealed record Device(string Id, string Hash, DateTimeOffset Paired, DateTimeOffset Used, PushSubscription? Push);
}
