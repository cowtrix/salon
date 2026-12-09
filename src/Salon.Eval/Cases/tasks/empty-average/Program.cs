using Shop;

var basket = new Basket();
basket.Add(new Line("tea", 2, 250));
basket.Add(new Line("jam", 1, 101));
return new Basket().AverageItemPrice() == 0 && basket.AverageItemPrice() == 200 ? 0 : 1;
