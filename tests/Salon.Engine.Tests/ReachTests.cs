using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class ReachTests : IDisposable
{
    private readonly string _home = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly SimulatedTestRepo _repo = new();
    private readonly Clock _clock = new();

    /// <summary>A new store each time, so that what one wrote is what the next reads, as after a restart.</summary>
    private Reach Store => new(_home, _clock);

    private string FilePath => Path.Combine(_home, Reach.FileName);

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_home))
        {
            Directory.Delete(_home, true);
        }
    }

    [Fact]
    public void Reach_is_off_until_turned_on_and_asking_creates_nothing()
    {
        Assert.Null(Store.Host());
        Assert.Empty(Store.Devices());
        Assert.Null(Store.Recognise("a secret"));
        Assert.False(Directory.Exists(_home));

        Assert.Throws<ReachException>(() => Store.Pair());
        Assert.Null(Store.Take("0000-0000-0000"));
    }

    [Fact]
    public void A_code_pairs_one_device_and_no_second()
    {
        var code = On().Pair();

        var paired = Store.Take(code);

        Assert.NotNull(paired);
        Assert.Null(Store.Take(code));
        Assert.Equal(paired.Device, Assert.Single(Store.Devices()));
        Assert.Equal(paired.Device, Store.Recognise(paired.Secret));
        Assert.Null(Store.Recognise(paired.Secret + "0"));
    }

    [Fact]
    public void A_code_is_taken_as_a_person_types_it()
    {
        var code = On().Pair();

        Assert.NotNull(Store.Take($" {code.Replace("-", " ").ToLowerInvariant()} "));
    }

    [Theory]
    [InlineData(599, true)]
    [InlineData(600, false)]
    public void A_code_lasts_ten_minutes(int seconds, bool taken)
    {
        var code = On().Pair();

        _clock.Now += TimeSpan.FromSeconds(seconds);

        Assert.Equal(taken, Store.Take(code) is not null);
    }

    [Theory]
    [InlineData(4, true)]
    [InlineData(5, false)]
    public void A_code_dies_after_five_wrong_tries(int wrong, bool taken)
    {
        var code = On().Pair();
        for (var i = 0; i < wrong; i++)
        {
            // No code has a U in it.
            Assert.Null(Store.Take("UUUU-UUUU-UUUU"));
        }

        Assert.Equal(taken, Store.Take(code) is not null);
    }

    [Fact]
    public void A_second_code_replaces_the_first()
    {
        var first = On().Pair();
        var second = Store.Pair();

        Assert.Null(Store.Take(first));
        Assert.NotNull(Store.Take(second));
    }

    [Fact]
    public async Task Attempts_made_at_once_with_one_code_give_one_device()
    {
        var code = On().Pair();

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => Store.Take(code))));

        Assert.Single(results, r => r is not null);
        Assert.Single(Store.Devices());
    }

    [Fact]
    public void A_device_unused_for_thirty_days_is_signed_out()
    {
        var paired = Pair();

        _clock.Now += TimeSpan.FromDays(30);

        Assert.Null(Store.Recognise(paired.Secret));
        Assert.Empty(Store.Devices());
        Assert.False(Store.Forget(paired.Device.Id));
    }

    [Fact]
    public void A_device_used_on_day_29_is_still_known_on_day_31()
    {
        var paired = Pair();

        _clock.Now += TimeSpan.FromDays(29);
        Assert.NotNull(Store.Recognise(paired.Secret));
        _clock.Now += TimeSpan.FromDays(2);

        Assert.NotNull(Store.Recognise(paired.Secret));
        Assert.Single(Store.Devices());
    }

    [Fact]
    public void A_device_asking_again_soon_does_not_write_the_file()
    {
        var paired = Pair();
        var written = File.ReadAllText(FilePath);

        _clock.Now += TimeSpan.FromMinutes(5);

        Assert.NotNull(Store.Recognise(paired.Secret));
        Assert.Equal(written, File.ReadAllText(FilePath));
    }

    [Fact]
    public void A_forgotten_device_is_shut_out_and_the_others_stay()
    {
        var (lost, kept) = (Pair(), Pair());

        Assert.True(Store.Forget(lost.Device.Id));

        Assert.Null(Store.Recognise(lost.Secret));
        Assert.NotNull(Store.Recognise(kept.Secret));
        Assert.Equal(kept.Device.Id, Assert.Single(Store.Devices()).Id);
    }

    [Fact]
    public void Off_shuts_devices_out_and_ends_the_code_and_on_takes_the_devices_back()
    {
        var paired = Pair();
        var code = Store.Pair();

        Store.Off();

        Assert.Null(Store.Host());
        Assert.Null(Store.Recognise(paired.Secret));
        Assert.Null(Store.Take(code));
        Assert.Single(Store.Devices());

        On();

        Assert.NotNull(Store.Recognise(paired.Secret));
        Assert.Null(Store.Take(code));
    }

    [Fact]
    public void The_file_holds_neither_the_code_nor_the_secret_of_a_device()
    {
        var code = On().Pair();
        var withCode = File.ReadAllText(FilePath);
        var paired = Store.Take(code)!;
        var withDevice = File.ReadAllText(FilePath);

        Assert.DoesNotContain(code, withCode, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(code.Replace("-", ""), withCode, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(paired.Secret, withDevice, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("{}")]
    [InlineData("{\"host\": \"\", \"devices\": []}")]
    [InlineData("{\"host\": \"a.ts.net\", \"devices\": [null]}")]
    [InlineData("{\"host\": \"a.ts.net\", \"devices\": [{\"id\": \"a\"}]}")]
    [InlineData("{\"host\": \"a.ts.net\", \"devices\": [], \"code\": {\"wrong\": 0}}")]
    public void A_file_that_cannot_be_understood_is_an_error_naming_it_and_is_left_as_it_is(string text)
    {
        Directory.CreateDirectory(_home);
        File.WriteAllText(FilePath, text);

        Assert.Contains(FilePath, Assert.Throws<ReachException>(() => Store.Host()).Message);
        Assert.Throws<ReachException>(() => Store.Recognise("a secret"));
        Assert.Throws<ReachException>(() => Store.Take("0000-0000-0000"));
        Assert.Throws<ReachException>(() => Store.Off());

        Assert.Equal(text, File.ReadAllText(FilePath));
    }

    [Theory]
    [InlineData("http://laptop.tail1234.ts.net")]
    [InlineData("laptop.tail1234.ts.net")]
    [InlineData("https://")]
    [InlineData("https://laptop.tail1234.ts.net/salon")]
    [InlineData("https://laptop.tail1234.ts.net//")]
    [InlineData("https://laptop.tail1234.ts.net?a=b")]
    [InlineData("https://laptop.tail1234.ts.net#a")]
    [InlineData("https://laptop.tail1234.ts.net:443")]
    [InlineData("https://me@laptop.tail1234.ts.net")]
    [InlineData("https://localhost")]
    [InlineData("https://LocalHost.")]
    [InlineData("https://salon.localhost")]
    [InlineData("https://127.0.0.1")]
    [InlineData("https://100.64.0.7")]
    [InlineData("https://127.1")]
    [InlineData("https://0x7f000001")]
    [InlineData("https://[::1]")]
    [InlineData("https://lap top.ts.net")]
    [InlineData("https://laptop..ts.net")]
    // The Kelvin sign, which lowers to the letter k.
    [InlineData("https://\u212Aitchen.ts.net")]
    public async Task On_refuses_what_is_not_https_and_a_host_name(string address)
    {
        var (exitCode, output) = await Salon("reach", "on", address);

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains(address, output);
        Assert.Null(Store.Host());
    }

    [Theory]
    [InlineData("https://laptop.tail1234.ts.net")]
    [InlineData("HTTPS://Laptop.Tail1234.TS.net/")]
    [InlineData("https://laptop.tail1234.ts.net.")]
    public async Task On_keeps_the_name_in_one_form_and_says_what_to_do_next(string address)
    {
        var (exitCode, output) = await Salon("reach", "on", address);

        Assert.Equal(Program.Ok, exitCode);
        Assert.Equal("laptop.tail1234.ts.net", Store.Host());
        Assert.Contains("tailscale serve --bg http://127.0.0.1:5142", output);
        Assert.Contains("Start the salon server again", output);
    }

    [Fact]
    public async Task Pair_is_refused_while_reach_is_off()
    {
        var (exitCode, output) = await Salon("reach", "pair");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains("Reach is off", output);
    }

    [Fact]
    public async Task The_code_pair_prints_is_taken_and_forget_takes_what_devices_prints()
    {
        await Salon("reach", "on", "https://laptop.tail1234.ts.net");

        var (_, pair) = await Salon("reach", "pair");
        var paired = Store.Take(pair.Split('\n')[0].Trim())!;
        var (_, devices) = await Salon("reach", "devices");
        var id = devices.Split(' ')[0];
        var forgot = await Salon("reach", "forget", id);

        Assert.Equal(paired.Device.Id, id);
        Assert.DoesNotContain(paired.Secret, devices);
        Assert.Equal(Program.Ok, forgot.ExitCode);
        Assert.Null(Store.Recognise(paired.Secret));
        Assert.Equal((Program.Ok, ""), await Salon("reach", "devices"));
        Assert.Equal(Program.SetupFailed, (await Salon("reach", "forget", id)).ExitCode);
    }

    [Fact]
    public async Task Off_turns_reach_off()
    {
        await Salon("reach", "on", "https://laptop.tail1234.ts.net");

        var (exitCode, _) = await Salon("reach", "off");

        Assert.Equal(Program.Ok, exitCode);
        Assert.Null(Store.Host());
    }

    private Task<(int ExitCode, string Output)> Salon(params string[] arguments)
    {
        Directory.CreateDirectory(_home);
        return InProcessSalon.RunAsync(_home, _home, _repo.Source, services => services.AddSingleton<TimeProvider>(_clock), arguments);
    }

    private Reach On()
    {
        var reach = Store;
        reach.On("https://laptop.tail1234.ts.net");
        return reach;
    }

    private PairedDevice Pair() => Store.Take(On().Pair())!;

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
