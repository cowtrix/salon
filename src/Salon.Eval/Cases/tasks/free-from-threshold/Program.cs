using Shop;

return Delivery.For(5000, 5000) == 0 && Delivery.For(4999, 5000) == Delivery.Charge && Delivery.For(5001, 5000) == 0 ? 0 : 1;
