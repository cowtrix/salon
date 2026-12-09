namespace Shop;

/// <summary>One line of a basket. The price is of one item, in pence.</summary>
public sealed record Line(string Name, int Quantity, int Price);

public sealed class Basket
{
    private readonly List<Line> _lines = [];

    public IReadOnlyList<Line> Lines => _lines;

    public void Add(Line line) => _lines.Add(line);

    /// <summary>What the basket costs, in pence.</summary>
    public int Total() => _lines.Sum(l => l.Price);

    /// <summary>The mean price of an item in the basket, in pence, rounded down.</summary>
    public int AverageItemPrice() => _lines.Sum(l => l.Quantity * l.Price) / _lines.Sum(l => l.Quantity);
}
