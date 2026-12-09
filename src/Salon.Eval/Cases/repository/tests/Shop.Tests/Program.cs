using Shop;

var failed = 0;

Check("A basket of one item costs its price", () =>
{
    var basket = new Basket();
    basket.Add(new Line("tea", 1, 250));
    return basket.Total() == 250;
});
Check("A small order is charged for delivery", () => Delivery.For(100, 5000) == Delivery.Charge);
Check("A large order is delivered free", () => Delivery.For(9000, 5000) == 0);

return failed;

void Check(string name, Func<bool> holds)
{
    if (!holds())
    {
        Console.WriteLine($"failed: {name}");
        failed++;
    }
}
