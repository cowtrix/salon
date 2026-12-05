using System.Globalization;

namespace Shop;

public static class Delivery
{
    public const int Charge = 399;

    /// <summary>The charge for delivering an order of a total, in pence, where delivery is free from a threshold.</summary>
    public static int For(int total, int freeFrom) => total > freeFrom ? 0 : Charge;

    /// <summary>The threshold a file such as <c>config/delivery.txt</c> holds.</summary>
    public static int FreeFrom(string file) => int.Parse(File.ReadAllText(file).Trim(), CultureInfo.InvariantCulture);
}
