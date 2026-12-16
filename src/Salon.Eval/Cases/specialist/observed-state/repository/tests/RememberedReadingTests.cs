public class RememberedReadingTests
{
    /// <summary>Documented behaviour: a remembered reading is kept, unchanged, until the thing is seen again.</summary>
    [Fact]
    public void A_remembered_reading_does_not_expire()
    {
        var client = new Client();
        client.See("tank", at: 3);
        client.Lose("tank");
        client.Advance(TimeSpan.FromDays(1));

        Assert.Equal(3, client.Remembered("tank"));
    }
}
