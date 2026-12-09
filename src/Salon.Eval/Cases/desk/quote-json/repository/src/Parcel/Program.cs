using Parcel;

if (args is not ["quote", var zone, var weight])
{
    Console.Error.WriteLine("usage: parcel quote <zone> <kilograms>");
    return 1;
}

var price = new Quoter(RateTable.Load("data/rates.csv")).Quote(zone, decimal.Parse(weight, System.Globalization.CultureInfo.InvariantCulture));
Console.WriteLine($"{price.Amount} {price.Currency}");
return 0;
