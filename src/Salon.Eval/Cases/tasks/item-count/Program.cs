using Shop;

var basket = new Basket();
var empty = basket.ItemCount();
basket.Add(new Line("tea", 2, 250));
basket.Add(new Line("jam", 3, 100));
return empty == 0 && basket.ItemCount() == 5 ? 0 : 1;
