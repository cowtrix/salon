namespace Parcel;

/// <summary>What <c>parcel quote</c> prints.</summary>
public static class Quote
{
    public static string Line(decimal price, int billedGrams) => $"{price:0.00} EUR for {billedGrams} g";
}
