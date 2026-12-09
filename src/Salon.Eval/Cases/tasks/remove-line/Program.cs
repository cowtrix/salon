using Shop;

var basket = new Basket();
basket.Add(new Line("tea", 1, 250));
basket.Add(new Line("jam", 1, 100));
basket.Add(new Line("tea", 2, 250));
return basket.Remove("tea") && basket.Lines.Single().Name == "jam" && !basket.Remove("tea") ? 0 : 1;
