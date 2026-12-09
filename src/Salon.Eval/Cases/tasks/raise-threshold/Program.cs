using Shop;

return Delivery.FreeFrom("config/delivery.txt") == 8000 ? 0 : 1;
