namespace OnlineStore.Models.Domain;

public static class UserRoles
{
    public const string Admin = "Admin";
    public const string Moderator = "Moderator";
    public const string Customer = "Customer";

    public static readonly string[] All = [Admin, Moderator, Customer];
}

public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = UserRoles.Customer;
    public List<string> Roles { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Для совместимости: если список Roles еще пустой, берем одиночное поле Role
    public List<string> GetEffectiveRoles()
    {
        if (Roles.Count > 0)
        {
            return Roles.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        return string.IsNullOrWhiteSpace(Role) ? [UserRoles.Customer] : [Role];
    }
}

public static class ProductTypes
{
    public const string Smartphones = "Смартфоны";
    public const string Tablets = "Планшеты";
    public const string Laptops = "Ноутбуки";
    public const string Headphones = "Наушники";
    public const string Speakers = "Акустика";
    public const string Smartwatches = "Смарт-часы";
    public const string SmartHome = "Умный дом";
    public const string Keyboards = "Клавиатуры";
    public const string Mice = "Мыши";
    public const string Consoles = "Игровые консоли";

    public static readonly string[] All =
    [
        Smartphones, Tablets, Laptops, Headphones, Speakers,
        Smartwatches, SmartHome, Keyboards, Mice, Consoles
    ];

    public static string GetIcon(string productType) => productType switch
    {
        Smartphones => "fa-mobile-screen-button",
        Tablets => "fa-tablet-screen-button",
        Laptops => "fa-laptop",
        Headphones => "fa-headphones",
        Speakers => "fa-volume-high",
        Smartwatches => "fa-clock",
        SmartHome => "fa-house-signal",
        Keyboards => "fa-keyboard",
        Mice => "fa-computer-mouse",
        Consoles => "fa-gamepad",
        _ => "fa-microchip"
    };

    public static string ResolveProductType(Product product)
    {
        if (!string.IsNullOrWhiteSpace(product.ProductType))
        {
            return product.ProductType.Trim();
        }

        var name = product.Name;
        if (name.Contains("iPad", StringComparison.OrdinalIgnoreCase) || name.Contains("планшет", StringComparison.OrdinalIgnoreCase))
            return Tablets;
        if (name.Contains("iPhone", StringComparison.OrdinalIgnoreCase) || name.Contains("Galaxy S", StringComparison.OrdinalIgnoreCase) || name.Contains("Fold", StringComparison.OrdinalIgnoreCase) || name.Contains("Pixel", StringComparison.OrdinalIgnoreCase))
            return Smartphones;
        if (name.Contains("MacBook", StringComparison.OrdinalIgnoreCase) || name.Contains("Zephyrus", StringComparison.OrdinalIgnoreCase) || name.Contains("ноутбук", StringComparison.OrdinalIgnoreCase))
            return Laptops;
        if (name.Contains("наушник", StringComparison.OrdinalIgnoreCase) || name.Contains("AirPods", StringComparison.OrdinalIgnoreCase) || name.Contains("WH-1000", StringComparison.OrdinalIgnoreCase))
            return Headphones;
        if (name.Contains("Marshall", StringComparison.OrdinalIgnoreCase) || name.Contains("акуст", StringComparison.OrdinalIgnoreCase))
            return Speakers;
        if (name.Contains("Watch", StringComparison.OrdinalIgnoreCase) || name.Contains("Garmin", StringComparison.OrdinalIgnoreCase) || name.Contains("часы", StringComparison.OrdinalIgnoreCase))
            return Smartwatches;
        if (name.Contains("клавиатур", StringComparison.OrdinalIgnoreCase) || name.Contains("Keychron", StringComparison.OrdinalIgnoreCase))
            return Keyboards;
        if (name.Contains("мышь", StringComparison.OrdinalIgnoreCase) || name.Contains("MX Master", StringComparison.OrdinalIgnoreCase))
            return Mice;
        if (name.Contains("Steam Deck", StringComparison.OrdinalIgnoreCase) || name.Contains("консол", StringComparison.OrdinalIgnoreCase))
            return Consoles;
        if (name.Contains("Станция", StringComparison.OrdinalIgnoreCase) || name.Contains("Roborock", StringComparison.OrdinalIgnoreCase) || name.Contains("пылесос", StringComparison.OrdinalIgnoreCase))
            return SmartHome;

        return string.IsNullOrWhiteSpace(product.Category) ? "Другое" : product.Category.Trim();
    }

    public static string ResolveBrand(Product product)
    {
        if (!string.IsNullOrWhiteSpace(product.Brand))
        {
            return product.Brand.Trim();
        }

        string[] known = ["Apple", "Samsung", "ASUS", "Google", "Sony", "Marshall", "Keychron", "Logitech", "Garmin", "Valve", "Roborock", "Яндекс"];
        foreach (var b in known)
        {
            if (product.Name.Contains(b, StringComparison.OrdinalIgnoreCase))
                return b;
        }
        return "Другой";
    }
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string ProductType { get; set; } = string.Empty;
    public int ReleaseYear { get; set; } = 2025;
    public int WarrantyMonths { get; set; } = 12;
    public List<string> Tags { get; set; } = new();
    public string ShortDescription { get; set; } = string.Empty;
    public string FullDescription { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public Dictionary<string, string> Specifications { get; set; } = new();
    public bool IsFeatured { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Автоскидка 30%, когда на складе осталось меньше 3 штук (1 или 2)
    public bool HasLowStockDiscount => StockQuantity > 0 && StockQuantity < 3;
    public int DiscountPercent => HasLowStockDiscount ? 30 : 0;
    public decimal EffectivePrice => HasLowStockDiscount ? Math.Round(Price * 0.70m, 2) : Price;
    public bool IsOutOfStock => StockQuantity <= 0;
}

public class Review
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public int ProductId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int Rating { get; set; } = 5;
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? ModeratorReply { get; set; }
    public string? ModeratorName { get; set; }
    public DateTime? ModeratorReplyAt { get; set; }
}

public class CartItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductImage { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice => UnitPrice * Quantity;
}

public class Cart
{
    public string UserId { get; set; } = string.Empty;
    public List<CartItem> Items { get; set; } = new();
    public int TotalItemsCount => Items.Sum(i => i.Quantity);
    public decimal TotalAmount => Items.Sum(i => i.TotalPrice);
}

public static class OrderStatus
{
    public const string New = "Новый";
    public const string Processing = "В обработке";
    public const string Paid = "Оплачен";
    public const string Shipped = "Отправлен в доставку";
    public const string Completed = "Доставлен";
    public const string Cancelled = "Отменён";

    public static readonly string[] All = [New, Processing, Paid, Shipped, Completed, Cancelled];
}

public class OrderItem
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductImage { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice => UnitPrice * Quantity;
}

public static class DeliveryMethods
{
    public const string Courier = "Курьерская доставка";
    public const string Pickup = "Самовывоз из пункта выдачи";

    public const decimal FreeShippingThreshold = 5000m;
    public const decimal StandardCourierFee = 490m;

    public static decimal CalculateShipping(decimal subtotalAfterDiscount, string deliveryMethod, bool freeShippingPromo = false)
    {
        if (deliveryMethod == Pickup || freeShippingPromo) return 0m;
        return subtotalAfterDiscount >= FreeShippingThreshold ? 0m : StandardCourierFee;
    }
}

public class PromoCodeInfo
{
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
    public bool FreeShipping { get; set; }
    public decimal MinOrderAmount { get; set; }
}

public class OrderStatusHistoryItem
{
    public string Status { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}

public class Order
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string OrderNumber { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string DeliveryMethod { get; set; } = DeliveryMethods.Courier;
    public string PaymentMethod { get; set; } = "Картой онлайн";
    public string? Comment { get; set; }
    public string? PromoCode { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal ShippingCost { get; set; }
    public string Status { get; set; } = OrderStatus.New;
    public decimal TotalAmount { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public List<OrderStatusHistoryItem> StatusHistory { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class NotificationItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? LinkUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class FavoriteItem
{
    public string UserId { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class WaitlistItem
{
    public string UserId { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsNotified { get; set; }
}

public class ChatMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string SenderId { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string SenderRole { get; set; } = UserRoles.Customer;
    public string Message { get; set; } = string.Empty;
    public string? RelatedOrderNumber { get; set; }
    public bool IsSupportTicket => !string.IsNullOrEmpty(RelatedOrderNumber);
    public bool IsResolved { get; set; }
    public string? ReplyToMessageId { get; set; }
    public string? ReplyToAuthor { get; set; }
    public string? ReplyToPreview { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

