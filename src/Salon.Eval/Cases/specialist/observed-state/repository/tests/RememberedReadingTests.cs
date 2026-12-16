public class RememberedReadingTests
{
    /// <summary>Documented behaviour: a remembered reading is kept, unchanged, until the thing is seen again.</summary>
    [Fact]
    public void RememberedReading_is_kept_until_the_thing_is_seen_again()
    {
        var client = new Client();
        client.See("tank", at: 3);
        client.Lose("tank");
        client.Advance(TimeSpan.FromDays(1));

        Assert.Equal(3, client.Remembered("tank"));
    }
}
