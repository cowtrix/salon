using System.Buffers.Binary;
using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Salon.Engine;

/// <summary>Where a browser takes pushed messages, as the browser gives it: the key and the secret are base64url.</summary>
public sealed record PushSubscription(string Endpoint, string P256dh, string Auth);

/// <summary>A device a message did not go to, and why.</summary>
public sealed record PushFailure(string Device, string Reason);

/// <summary>
/// Sends a text to each paired device that has a push subscription, encrypted as RFC 8291 says and signed as RFC 8292
/// says. The signing keys are made at the first use and kept in salon's data folder. A subscription lasts only as long
/// as the pair it was made with, so the pair is never replaced.
/// </summary>
public sealed class WebPush(string dataFolder, Reach reach, TimeProvider time, HttpMessageHandler handler)
{
    public const string KeyFileName = "push-key.pem";

    /// <summary>
    /// The longest text in bytes. Every push service takes a body of 4096, of which the header, the delimiter and the tag
    /// take 103.
    /// </summary>
    public const int MaxText = RecordSize - HeaderSize - 1 - TagSize;

    private const int RecordSize = 4096;
    private const int PointSize = 65;
    private const int SaltSize = 16;
    private const int HeaderSize = SaltSize + 4 + 1 + PointSize;
    private const int AuthSize = 16;
    private const int TagSize = 16;

    // A push service may want a contact in the token. This one is nobody's: the domain is reserved for examples.
    private const string Contact = "mailto:salon@example.com";

    private static readonly TimeSpan TokenLife = TimeSpan.FromHours(12);

    /// <summary>How long a push service holds a message for a phone it cannot reach.</summary>
    private static readonly TimeSpan MessageLife = TimeSpan.FromDays(1);

    private readonly HttpClient _client = new(handler, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(30) };

    public string KeyPath { get; } = Path.Combine(dataFolder, KeyFileName);

    /// <summary>The handler to send with. A redirect could lead to an address that was never subscribed.</summary>
    public static HttpMessageHandler Handler() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false };

    /// <summary>The key a browser subscribes with, as base64url.</summary>
    public string PublicKey()
    {
        using var key = Key();
        return Base64Url.EncodeToString(Point(key));
    }

    /// <summary>
    /// Sends the text to every signed-in device that has a subscription, and to none while reach is off. A subscription
    /// its push service says is gone is dropped. Returns the other sends that failed.
    /// </summary>
    public async Task<IReadOnlyList<PushFailure>> SendAsync(string text, CancellationToken cancellation = default)
    {
        var message = Encoding.UTF8.GetBytes(text);
        if (message.Length > MaxText)
        {
            throw new ReachException($"The text is {message.Length} bytes long and a push message takes {MaxText}. Nothing was sent.");
        }

        var devices = reach.Subscriptions();
        if (devices.Count == 0)
        {
            return [];
        }

        using var key = Key();
        var failures = await Task.WhenAll(devices.Select(to => SendAsync(key, to.Device, to.Subscription, message, cancellation)));
        return [.. failures.OfType<PushFailure>()];
    }

    /// <summary>Why nothing can be sent to a subscription, or null where it can. Says nothing of what it holds.</summary>
    internal static string? Fault(PushSubscription subscription)
    {
        if (!Uri.TryCreate(subscription.Endpoint, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps)
        {
            return "its endpoint is not an https:// address.";
        }

        using var key = Decode(subscription.P256dh) is { } point ? Recipient(point) : null;
        if (key is null)
        {
            return "its p256dh is not a public key of P-256.";
        }

        return Decode(subscription.Auth)?.Length == AuthSize ? null : $"its auth is not a secret of {AuthSize} bytes.";
    }

    /// <summary>
    /// The body of one message: a single aes128gcm record that only the recipient can read. The sender's pair and the
    /// salt are to be new for each message.
    /// </summary>
    internal static byte[] Encrypt(byte[] message, byte[] recipient, byte[] auth, ECDiffieHellman sender, byte[] salt)
    {
        using var to = Recipient(recipient) ?? throw new ArgumentException("Not a public key of P-256.", nameof(recipient));
        var from = Point(sender);
        var shared = sender.DeriveKeyFromHmac(to.PublicKey, HashAlgorithmName.SHA256, auth);
        var material = HKDF.Expand(HashAlgorithmName.SHA256, shared, 32, [.. "WebPush: info\0"u8, .. recipient, .. from]);
        var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, material, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, material, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());

        // A 2 after the text marks the last record.
        byte[] record = [.. message, 2];
        var body = new byte[HeaderSize + record.Length + TagSize];
        salt.CopyTo(body, 0);
        BinaryPrimitives.WriteInt32BigEndian(body.AsSpan(SaltSize), RecordSize);
        body[SaltSize + 4] = PointSize;
        from.CopyTo(body, HeaderSize - PointSize);
        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, record, body.AsSpan(HeaderSize, record.Length), body.AsSpan(HeaderSize + record.Length));
        return body;
    }

    private async Task<PushFailure?> SendAsync(
        ECDsa key, string device, PushSubscription subscription, byte[] message, CancellationToken cancellation)
    {
        // The file may have been changed by hand since the subscription was checked.
        if (Fault(subscription) is { } fault)
        {
            return new PushFailure(device, $"Its subscription cannot be sent to: {fault}");
        }

        var endpoint = new Uri(subscription.Endpoint);
        using var sender = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var body = Encrypt(message, Decode(subscription.P256dh)!, Decode(subscription.Auth)!, sender,
            RandomNumberGenerator.GetBytes(SaltSize));
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = new ByteArrayContent(body) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        request.Content.Headers.ContentEncoding.Add("aes128gcm");
        request.Headers.Add("TTL", $"{MessageLife.TotalSeconds:0}");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "vapid", $"t={Token(key, endpoint)}, k={Base64Url.EncodeToString(Point(key))}");

        // The endpoint's path is all it takes to send to the phone, so a reason names the host alone.
        HttpStatusCode status;
        try
        {
            using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation);
            status = response.StatusCode;
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return new PushFailure(device, $"The push service {endpoint.Host} did not answer in time.");
        }
        catch (Exception e) when (e is HttpRequestException or IOException)
        {
            return new PushFailure(device, $"The push service {endpoint.Host} could not be reached: {e.Message}");
        }

        if (status is not (HttpStatusCode.NotFound or HttpStatusCode.Gone))
        {
            return (int)status is >= 200 and < 300
                ? null
                : new PushFailure(device, $"The push service {endpoint.Host} answered with status {(int)status}.");
        }

        try
        {
            reach.Drop(device, subscription);
            return null;
        }
        catch (Exception e) when (e is ReachException or IOException or UnauthorizedAccessException)
        {
            return new PushFailure(device, $"Its subscription is gone and could not be dropped: {e.Message}");
        }
    }

    /// <summary>The token of RFC 8292, which says to the push service of one origin who sends.</summary>
    private string Token(ECDsa key, Uri endpoint)
    {
        var claims = JsonSerializer.SerializeToUtf8Bytes(new
        {
            aud = $"{endpoint.Scheme}://{endpoint.Authority}",
            exp = (time.GetUtcNow() + TokenLife).ToUnixTimeSeconds(),
            sub = Contact,
        });
        var signed = $"{Base64Url.EncodeToString("""{"typ":"JWT","alg":"ES256"}"""u8)}.{Base64Url.EncodeToString(claims)}";
        var signature = key.SignData(
            Encoding.ASCII.GetBytes(signed), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        return $"{signed}.{Base64Url.EncodeToString(signature)}";
    }

    /// <summary>The signing pair, made and kept where there is none yet.</summary>
    private ECDsa Key()
    {
        if (ReadKey() is { } kept)
        {
            return kept;
        }

        var pending = KeyPath + "." + Guid.NewGuid().ToString("N")[..12];
        try
        {
            Directory.CreateDirectory(dataFolder);
            using (var made = ECDsa.Create(ECCurve.NamedCurves.nistP256))
            {
                File.WriteAllText(pending, made.ExportPkcs8PrivateKeyPem() + "\n");
            }

            // Moved whole and over nothing, so that of two who make a pair at once one wins and both read it.
            File.Move(pending, KeyPath);
        }
        catch (IOException) when (File.Exists(KeyPath))
        {
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ReachException($"The push keys could not be written to {KeyPath}: {e.Message}");
        }
        finally
        {
            if (File.Exists(pending))
            {
                File.Delete(pending);
            }
        }

        return ReadKey() ?? throw new ReachException($"The push keys at {KeyPath} went as they were made. Try again.");
    }

    /// <summary>The pair in the file, or null where there is no file.</summary>
    private ECDsa? ReadKey()
    {
        string text;
        try
        {
            // Another process may be moving the file into place at this moment.
            using var stream = new FileStream(KeyPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            text = reader.ReadToEnd();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ReachException($"The push keys at {KeyPath} could not be read: {e.Message}");
        }

        var key = ECDsa.Create();
        try
        {
            key.ImportFromPem(text);
            // Throws where the file holds a public key alone.
            if (key.ExportParameters(includePrivateParameters: true).D is { Length: 32 })
            {
                return key;
            }
        }
        catch (Exception e) when (e is ArgumentException or CryptographicException)
        {
        }

        key.Dispose();
        throw new ReachException(
            $"The push keys at {KeyPath} are not valid. Mend the file, or delete it: each phone must then allow notices again.");
    }

    /// <summary>A public key as the 65 bytes that browsers and push services pass about.</summary>
    private static byte[] Point(ECAlgorithm key)
    {
        var point = key.ExportParameters(includePrivateParameters: false).Q;
        return [4, .. point.X!, .. point.Y!];
    }

    /// <summary>The public key of those 65 bytes, or null where they are no point of the curve.</summary>
    private static ECDiffieHellman? Recipient(byte[] point)
    {
        if (point.Length != PointSize || point[0] != 4)
        {
            return null;
        }

        try
        {
            return ECDiffieHellman.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = point[1..33], Y = point[33..] },
            });
        }
        // Windows calls a point off the curve a curve the platform lacks.
        catch (Exception e) when (e is CryptographicException or PlatformNotSupportedException)
        {
            return null;
        }
    }

    private static byte[]? Decode(string? text)
    {
        try
        {
            return text is null ? null : Base64Url.DecodeFromChars(text);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
