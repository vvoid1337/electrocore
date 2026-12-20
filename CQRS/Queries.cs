using OnlineStore.Models.Domain;

namespace OnlineStore.CQRS.Queries;

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string ProductType { get; set; } = string.Empty;
    public int ReleaseYear { get; set; }
    public int WarrantyMonths { get; set; }
    public List<string> Tags { get; set; } = new();
    public string ShortDescription { get; set; } = string.Empty;
    public string FullDescription { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public Dictionary<string, string> Specifications { get; set; } = new();
    public bool IsFeatured { get; set; }
    public bool HasLowStockDiscount { get; set; }
    public int DiscountPercent { get; set; }
    public decimal EffectivePrice { get; set; }
    public bool IsOutOfStock { get; set; }
    public double AverageRating { get; set; }
    public int ReviewsCount { get; set; }
    public bool IsInFavorites { get; set; }
    public bool IsInComparison { get; set; }
    public bool IsInWaitlist { get; set; }
}

public class ProductDetailsDto
{
    public ProductDto Product { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public List<ProductDto> SimilarProducts { get; set; } = new();
}

public class CartDto
{
    public string UserId { get; set; } = string.Empty;
    public List<CartItem> Items { get; set; } = new();
    public int TotalItemsCount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal FreeShippingThreshold => DeliveryMethods.FreeShippingThreshold;
    public decimal ShippingCost => TotalAmount >= DeliveryMethods.FreeShippingThreshold || TotalAmount == 0 ? 0m : DeliveryMethods.StandardCourierFee;
    public decimal AmountToFreeShipping => Math.Max(0m, DeliveryMethods.FreeShippingThreshold - TotalAmount);
}

public class UserDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class OrderItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductImage { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPrice { get; set; }
}

public class OrderStatusHistoryItemDto
{
    public string Status { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
}

public class OrderDto
{
    public string Id { get; set; } = string.Empty;
    public string OrderNumber { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string DeliveryMethod { get; set; } = DeliveryMethods.Courier;
    public string PaymentMethod { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public string? PromoCode { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal ShippingCost { get; set; }
    public string Status { get; set; } = OrderStatus.New;
    public decimal TotalAmount { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
    public List<OrderStatusHistoryItemDto> StatusHistory { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}

public class NotificationDto
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? LinkUrl { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ChatMessageDto
{
    public string Id { get; set; } = string.Empty;
    public string SenderId { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string SenderRole { get; set; } = UserRoles.Customer;
    public string Message { get; set; } = string.Empty;
    public string? RelatedOrderNumber { get; set; }
    public bool IsSupportTicket { get; set; }
    public bool IsResolved { get; set; }
    public string? ReplyToMessageId { get; set; }
    public string? ReplyToAuthor { get; set; }
    public string? ReplyToPreview { get; set; }
    public DateTime Timestamp { get; set; }
}

public record FacetOptionDto(string Value, int Count);

public class CatalogFilterMetadataDto
{
    public List<string> Categories { get; set; } = new();
    public List<FacetOptionDto> ProductTypes { get; set; } = new();
    public List<FacetOptionDto> Brands { get; set; } = new();
    public List<FacetOptionDto> Years { get; set; } = new();
    public List<FacetOptionDto> Tags { get; set; } = new();
    public decimal CatalogMinPrice { get; set; }
    public decimal CatalogMaxPrice { get; set; }
    public int DiscountsCount { get; set; }
    public int InStockCount { get; set; }
    public int FilteredCount { get; set; }
}

public class ComparisonGroupDto
{
    public string ProductType { get; set; } = string.Empty;
    public List<ProductDto> Products { get; set; } = new();
    public List<ProductDto> SuggestedProducts { get; set; } = new();
}

public class ComparisonPageDto
{
    public List<ComparisonGroupDto> Groups { get; set; } = new();
    public string? ActiveType { get; set; }
    public ComparisonGroupDto? ActiveGroup =>
        Groups.FirstOrDefault(g => g.ProductType.Equals(ActiveType, StringComparison.OrdinalIgnoreCase))
        ?? Groups.FirstOrDefault();
    public int TotalCount => Groups.Sum(g => g.Products.Count);
}

public record GetProductsQuery(
    string? Category = null,
    string? SearchQuery = null,
    string? SortBy = null,
    bool OnlyDiscounts = false,
    string? CurrentUserId = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    bool OnlyInStock = false,
    string? Brand = null,
    string? ProductType = null,
    List<string>? Brands = null,
    double? MinRating = null,
    int? ReleaseYear = null,
    List<string>? Tags = null
) : IQuery<List<ProductDto>>;

public record GetCatalogFacetsQuery(
    string? Category = null,
    string? ProductType = null,
    string? SearchQuery = null,
    bool OnlyDiscounts = false,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    bool OnlyInStock = false,
    List<string>? Brands = null,
    double? MinRating = null,
    int? ReleaseYear = null,
    List<string>? Tags = null
) : IQuery<CatalogFilterMetadataDto>;

public record GetProductByIdQuery(int ProductId, string? CurrentUserId = null) : IQuery<ProductDetailsDto?>;

public record GetCategoriesQuery() : IQuery<List<string>>;

public record GetCartQuery(string UserId) : IQuery<CartDto>;

public record GetUserOrdersQuery(string UserId) : IQuery<List<OrderDto>>;
public record GetAllOrdersQuery(string? StatusFilter = null) : IQuery<List<OrderDto>>;
public record GetOrderByIdQuery(string OrderId) : IQuery<OrderDto?>;

public record GetFavoritesQuery(string UserId) : IQuery<List<ProductDto>>;
public record GetComparisonQuery(string UserId) : IQuery<List<ProductDto>>;
public record GetComparisonGroupsQuery(string UserId, string? SelectedType = null) : IQuery<ComparisonPageDto>;
public record GetWaitlistQuery(string UserId) : IQuery<List<ProductDto>>;

public record GetNotificationsQuery(string UserId) : IQuery<List<NotificationDto>>;
public record GetUnreadNotificationsCountQuery(string UserId) : IQuery<int>;

public record GetAllUsersQuery() : IQuery<List<UserDto>>;
public record GetUserByIdQuery(string UserId) : IQuery<UserDto?>;
public record GetAllRolesQuery() : IQuery<List<string>>;

public class ReviewAdminDto
{
    public string Id { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductImageUrl { get; set; } = string.Empty;
    public string ProductCategory { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? ModeratorReply { get; set; }
    public string? ModeratorName { get; set; }
    public DateTime? ModeratorReplyAt { get; set; }
}

public record GetAllReviewsQuery(string? Filter = null) : IQuery<List<ReviewAdminDto>>;

public record GetChatMessagesQuery(bool SupportOnly = false) : IQuery<List<ChatMessageDto>>;

