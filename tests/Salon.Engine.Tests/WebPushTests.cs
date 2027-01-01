using System.Buffers.Binary;
using System.Buffers.Text;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class WebPushTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly Clock _clock = new();
    private readonly PushService _service = new();

    /// <summary>A new store each time, so that what one wrote is what the next reads, as after a restart.</summary>
    private Reach Store => new(_home, _clock);

    private WebPush Push => new(_home, Store, _clock, _service);

    private string FilePath => Path.Combine(_home, Reach.FileName);

    public void Dispose()
    {
        _service.Dispose();
        if (Directory.Exists(_home))
        {
            Directory.Delete(_home, true);
        }
    }

    /// <summary>
    /// RFC 8291, section 5 and appendix A. A phone shows nothing for a message it cannot decrypt and the push service
    /// still accepts it, so only this tells.
    /// </summary>
    [Fact]
    public void The_message_of_the_worked_example_of_RFC_8291_is_made_byte_for_byte()
    {
        var senderPublic = From("BP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A8");
        using var sender = ECDiffieHellman.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            D = From("yfWPiYE-n46HLnH0KqZOF1fJJU3MYrct3AELtAQ-oRw"),
            Q = new ECPoint { X = senderPublic[1..33], Y = senderPublic[33..] },
        });

        var body = WebPush.Encrypt(
            Encoding.UTF8.GetBytes("When I grow up, I want to be a watermelon"),
            From("BCVxsr7N_eNgVRqvHtD0zTZsEc6-VV-JvLexhqUzORcxaOzi6-AYWXvTBHm4bjyPjs7Vd8pZGH6SRpkNtoIAiw4"),
            From("BTBZMqHH6r4Tts7J_aSIgg"),
            sender,
            From("DGv6ra1nlYgDCS1FRnbzlw"));

        Assert.Equal(
            "DGv6ra1nlYgDCS1FRnbzlwAAEABBBP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3j"
            + "l7A_yl95bQpu6cVPTpK4Mqgkf1CXztLVBSt2Ks3oZwbuwXPXLWyouBWLVWGNWQexSgSxsj_Qulcy4a-fN",
            Base64Url.EncodeToString(body));
    }

    [Fact]
    public async Task A_phone_reads_each_message_with_its_own_key_and_no_two_share_a_salt_or_a_sender()
    {
        using var phone = new Phone();
        Subscribed(phone);

        Assert.Empty(await Push.SendAsync("Gate waits · salon · Remote control"));
        Assert.Empty(await Push.SendAsync("Gate waits · salon · Remote control"));

        var (first, second) = (_service.Requests[0], _service.Requests[1]);
        Assert.Equal("Gate waits · salon · Remote control", phone.Read(first.Body));
        Assert.Equal("Gate waits · salon · Remote control", phone.Read(second.Body));
        Assert.NotEqual(first.Body[..16], second.Body[..16]);
        Assert.NotEqual(first.Body[21..86], second.Body[21..86]);
        Assert.Equal((HttpMethod.Post, phone.Endpoint), (first.Method, first.Url.AbsoluteUri));
        Assert.Equal("aes128gcm", first.ContentEncoding);
        Assert.True(int.Parse(first.Ttl!) > 0);
    }

    [Theory]
    [InlineData("https://push.example.net/send/abc", "https://push.example.net")]
    [InlineData("https://push.example.net:8443/send/abc?v=1", "https://push.example.net:8443")]
    public async Task The_token_is_signed_with_the_kept_key_for_the_services_origin_and_lasts_a_day_at_most(
        string endpoint, string origin)
    {
        using var phone = new Phone(endpoint);
        Subscribed(phone);

        await Push.SendAsync("Question waits");

        var authorization = Assert.Single(_service.Requests).Authorization!;
        Assert.StartsWith("vapid t=", authorization);
        var parts = authorization["vapid t=".Length..].Split(", k=");
        var (token, key) = (parts[0].Split('.'), From(parts[1]));
        Assert.Equal(Push.PublicKey(), parts[1]);
        using var signer = ECDsa.Create(new ECParameters
        {
            Curve = ECCurve.NamedCurves.nistP256,
            Q = new ECPoint { X = key[1..33], Y = key[33..] },
        });
        // ES256 is the two numbers side by side, 64 bytes, and not the DER form.
        Assert.Equal(64, From(token[2]).Length);
        Assert.True(signer.VerifyData(Encoding.ASCII.GetBytes($"{token[0]}.{token[1]}"), From(token[2]),
            HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        using var header = JsonDocument.Parse(From(token[0]));
        Assert.Equal("ES256", header.RootElement.GetProperty("alg").GetString());
        using var claims = JsonDocument.Parse(From(token[1]));
        Assert.Equal(origin, claims.RootElement.GetProperty("aud").GetString());
        var expires = DateTimeOffset.FromUnixTimeSeconds(claims.RootElement.GetProperty("exp").GetInt64());
        Assert.InRange(expires - _clock.Now, TimeSpan.FromMinutes(1), TimeSpan.FromHours(24));
    }

    [Fact]
    public void The_keys_are_the_same_after_a_second_start()
    {
        var first = Push.PublicKey();

        Assert.Equal(first, Push.PublicKey());
        Assert.Equal(65, From(first).Length);
    }

    [Fact]
    public async Task Starts_at_once_end_with_one_pair()
    {
        using var together = new Barrier(8);

        var keys = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Factory.StartNew(
            () =>
            {
                var push = Push;
                together.SignalAndWait();
                return push.PublicKey();
            },
            TaskCreationOptions.LongRunning)));

        Assert.Single(keys.Distinct());
        Assert.Equal(keys[0], Push.PublicKey());
        Assert.Equal([WebPush.KeyFileName], Directory.GetFiles(_home).Select(Path.GetFileName));
    }

    [Fact]
    public void A_key_file_another_process_holds_open_for_deletion_is_still_read()
    {
        var first = Push.PublicKey();

        // Holds the file with delete access, as a process moving it into place does. A read that does not share delete fails.
        using (new FileStream(Push.KeyPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.DeleteOnClose))
        {
            Assert.Equal(first, Push.PublicKey());
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a key")]
    [InlineData("-----BEGIN PRIVATE KEY-----\nAAAA\n-----END PRIVATE KEY-----\n")]
    public void A_key_file_that_cannot_be_understood_is_an_error_naming_it_and_no_new_pair_is_made(string text)
    {
        Directory.CreateDirectory(_home);
        File.WriteAllText(Push.KeyPath, text);

        Assert.Contains(Push.KeyPath, Assert.Throws<ReachException>(() => Push.PublicKey()).Message);
        Assert.Equal(text, File.ReadAllText(Push.KeyPath));
    }

    [Theory]
    [InlineData("endpoint", "http://push.example.net/send/abc")]
    [InlineData("endpoint", "/send/abc")]
    [InlineData("endpoint", "not an address")]
    [InlineData("p256dh", "")]
    [InlineData("p256dh", "not base64!")]
    // The example's key with its last byte changed, which is no point of the curve.
    [InlineData("p256dh", "BCVxsr7N_eNgVRqvHtD0zTZsEc6-VV-JvLexhqUzORcxaOzi6-AYWXvTBHm4bjyPjs7Vd8pZGH6SRpkNtoIAiw0")]
    [InlineData("auth", "BTBZMqHH6r4Tts7J_aSI")]
    [InlineData("auth", "BTBZMqHH6r4Tts7J_aSIggAA")]
    public void A_bad_subscription_is_refused_and_the_one_the_device_had_stays(string part, string value)
    {
        using var phone = new Phone();
        var device = Subscribed(phone);
        var written = File.ReadAllText(FilePath);
        using var other = new Phone("https://push.example.net/send/other");
        var bad = part switch
        {
            "endpoint" => other.Subscription with { Endpoint = value },
            "p256dh" => other.Subscription with { P256dh = value },
            _ => other.Subscription with { Auth = value },
        };

        var refused = Assert.Throws<ReachException>(() => Store.Subscribe(device, bad));

        Assert.Contains(part, refused.Message);
        Assert.DoesNotContain(bad.Auth, refused.Message);
        Assert.Equal(written, File.ReadAllText(FilePath));
    }

    [Fact]
    public async Task A_new_subscription_replaces_the_one_the_device_had()
    {
        using var old = new Phone("https://push.example.net/send/old");
        using var anew = new Phone("https://push.example.net/send/new");
        var device = Subscribed(old);
        Assert.True(Store.Subscribe(device, anew.Subscription));

        await Push.SendAsync("Gate waits");

        Assert.Equal(anew.Endpoint, Assert.Single(_service.Requests).Url.AbsoluteUri);
    }

    [Fact]
    public async Task A_phone_paired_anew_is_sent_one_message_and_none_once_that_device_is_forgotten()
    {
        using var phone = new Phone();
        Subscribed(phone);
        var anew = Subscribed(phone);

        await Push.SendAsync("Gate waits");
        Assert.Single(_service.Requests);

        Store.Forget(anew);
        await Push.SendAsync("Gate waits");
        Assert.Single(_service.Requests);
    }

    [Fact]
    public async Task A_forgotten_device_is_sent_nothing_and_has_no_subscription_left()
    {
        using var lost = new Phone("https://push.example.net/send/lost");
        using var kept = new Phone("https://push.example.net/send/kept");
        var device = Subscribed(lost);
        Subscribed(kept);

        Store.Forget(device);
        await Push.SendAsync("Gate waits");

        Assert.Equal(kept.Endpoint, Assert.Single(_service.Requests).Url.AbsoluteUri);
        Assert.DoesNotContain(lost.Endpoint, File.ReadAllText(FilePath));
        Assert.False(Store.Subscribe(device, lost.Subscription));
    }

    [Fact]
    public async Task A_device_unused_for_thirty_days_is_sent_nothing()
    {
        using var phone = new Phone();
        Subscribed(phone);

        _clock.Now += TimeSpan.FromDays(30);
        await Push.SendAsync("Gate waits");

        Assert.Empty(_service.Requests);
    }

    [Fact]
    public async Task Nothing_is_sent_while_reach_is_off_and_the_subscription_is_there_when_it_is_on_again()
    {
        using var phone = new Phone();
        Subscribed(phone);

        Store.Off();
        await Push.SendAsync("Gate waits");
        Assert.Empty(_service.Requests);

        On();
        await Push.SendAsync("Gate waits");
        Assert.Single(_service.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Gone)]
    public async Task A_subscription_the_service_says_is_gone_is_dropped_and_the_device_stays(HttpStatusCode status)
    {
        using var phone = new Phone();
        Subscribed(phone);
        _service.Answer = () => status;

        Assert.Empty(await Push.SendAsync("Gate waits"));
        Assert.Empty(await Push.SendAsync("Gate waits"));

        Assert.Single(_service.Requests);
        Assert.Single(Store.Devices());
    }

    [Fact]
    public async Task A_subscription_taken_while_the_old_one_was_found_gone_is_kept()
    {
        using var old = new Phone("https://push.example.net/send/old");
        using var anew = new Phone("https://push.example.net/send/new");
        var device = Subscribed(old);
        _service.Answer = () =>
        {
            Store.Subscribe(device, anew.Subscription);
            return HttpStatusCode.Gone;
        };
        await Push.SendAsync("Gate waits");
        _service.Answer = () => HttpStatusCode.Created;

        await Push.SendAsync("Gate waits");

        Assert.Equal(anew.Endpoint, _service.Requests[^1].Url.AbsoluteUri);
    }

    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(null)]
    public async Task Another_failure_drops_nothing_and_is_reported_without_what_would_send_to_the_phone(HttpStatusCode? status)
    {
        using var phone = new Phone();
        var device = Subscribed(phone);
        _service.Answer = () => status ?? throw new HttpRequestException("No such host is known.");

        var failure = Assert.Single(await Push.SendAsync("the text of the notice"));

        Assert.Equal(device, failure.Device);
        Assert.Contains("push.example.net", failure.Reason);
        Assert.DoesNotContain("/send/", failure.Reason);
        Assert.DoesNotContain("the text of the notice", failure.Reason);
        Assert.DoesNotContain(phone.Subscription.Auth, failure.Reason);
        await Push.SendAsync("Gate waits");
        Assert.Equal(2, _service.Requests.Count);
    }

    [Fact]
    public async Task A_text_that_fills_4096_bytes_of_body_is_sent_and_a_longer_one_is_refused_before_it_is()
    {
        using var phone = new Phone();
        Subscribed(phone);
        // Two bytes each in UTF-8, so that a limit counted in characters would let too much through.
        var longest = new string('é', WebPush.MaxText / 2) + new string('a', WebPush.MaxText % 2);

        await Push.SendAsync(longest);
        var refused = await Assert.ThrowsAsync<ReachException>(() => Push.SendAsync(longest + "a"));

        var sent = Assert.Single(_service.Requests);
        Assert.Equal(4096, sent.Body.Length);
        Assert.Equal(longest, phone.Read(sent.Body));
        Assert.DoesNotContain("éé", refused.Message);
    }

    [Fact]
    public async Task A_file_written_before_there_were_subscriptions_keeps_its_devices_paired()
    {
        var secret = "a device's secret";
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
        Directory.CreateDirectory(_home);
        File.WriteAllText(FilePath, $$"""
            {
              "host": "laptop.tail1234.ts.net",
              "code": null,
              "devices": [
                { "id": "a1b2c3", "hash": "{{hash}}", "paired": "2026-12-20T12:00:00+00:00", "used": "2026-12-24T12:00:00+00:00" }
              ]
            }
            """);

        Assert.Equal("a1b2c3", Store.Recognise(secret)?.Id);
        Assert.Empty(await Push.SendAsync("Gate waits"));
        Assert.Empty(_service.Requests);
    }

    private static byte[] From(string base64Url) => Base64Url.DecodeFromChars(base64Url);

    private void On() => Store.On("https://laptop.tail1234.ts.net");

    /// <summary>A newly paired device with that phone's subscription, and its id.</summary>
    private string Subscribed(Phone phone)
    {
        On();
        var id = Store.Take(Store.Pair())!.Device.Id;
        Assert.True(Store.Subscribe(id, phone.Subscription));
        return id;
    }

    /// <summary>What a browser holds of its subscription, and how it reads a message, as RFC 8291 has it.</summary>
    private sealed class Phone(string endpoint = "https://push.example.net/send/abc") : IDisposable
    {
        private readonly ECDiffieHellman _key = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        private readonly byte[] _auth = RandomNumberGenerator.GetBytes(16);

        public string Endpoint => endpoint;

        public PushSubscription Subscription => new(endpoint, Base64Url.EncodeToString(Public), Base64Url.EncodeToString(_auth));

        private byte[] Public
        {
            get
            {
                var point = _key.ExportParameters(false).Q;
                return [4, .. point.X!, .. point.Y!];
            }
        }

        public string Read(byte[] body)
        {
            var salt = body[..16];
            Assert.InRange(BinaryPrimitives.ReadInt32BigEndian(body.AsSpan(16)), body.Length - 86, 4096);
            Assert.Equal(65, body[20]);
            var sender = body[21..86];
            using var from = ECDiffieHellman.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = sender[1..33], Y = sender[33..] },
            });
            var shared = _key.DeriveKeyFromHmac(from.PublicKey, HashAlgorithmName.SHA256, _auth);
            var material = HKDF.Expand(HashAlgorithmName.SHA256, shared, 32, [.. "WebPush: info\0"u8, .. Public, .. sender]);
            var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, material, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
            var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, material, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());
            var record = new byte[body.Length - 86 - 16];
            using var aes = new AesGcm(key, 16);
            aes.Decrypt(nonce, body.AsSpan(86, record.Length), body.AsSpan(body.Length - 16), record);
            Assert.Equal(2, record[^1]);
            return Encoding.UTF8.GetString(record[..^1]);
        }

        public void Dispose() => _key.Dispose();
    }

    private sealed record Request(
        HttpMethod Method, Uri Url, string? Authorization, string? Ttl, string ContentEncoding, byte[] Body);

    /// <summary>Takes the place of the push services: nothing leaves the test.</summary>
    private sealed class PushService : HttpMessageHandler
    {
        public List<Request> Requests { get; } = [];

        public Func<HttpStatusCode> Answer { get; set; } = () => HttpStatusCode.Created;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var sent = new Request(
                request.Method,
                request.RequestUri!,
                request.Headers.Authorization?.ToString(),
                request.Headers.TryGetValues("TTL", out var ttl) ? ttl.Single() : null,
                string.Join(",", request.Content!.Headers.ContentEncoding),
                await request.Content.ReadAsByteArrayAsync(cancellationToken));
            lock (Requests)
            {
                Requests.Add(sent);
            }

            return new HttpResponseMessage(Answer());
        }
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
