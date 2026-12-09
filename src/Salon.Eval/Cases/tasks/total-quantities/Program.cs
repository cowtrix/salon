using Shop;

var basket = new Basket();
basket.Add(new Line("tea", 2, 250));
basket.Add(new Line("jam", 3, 100));
return basket.Total() == 800 && new Basket().Total() == 0 ? 0 : 1;
