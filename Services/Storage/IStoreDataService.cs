using System.Collections.Concurrent;
using OnlineStore.Models.Domain;

namespace OnlineStore.Services.Storage;

public interface IStoreDataService
{

    List<Product> GetAllProducts();
    Product? GetProductById(int id);
    Product AddProduct(Product product);
    void UpdateProductStock(int id, int newStock);
    List<string> UpdateProductStockWithNotifications(int id, int newStock);
    void UpdateProduct(Product product);
    bool DeleteProduct(int id);

    List<User> GetAllUsers();
    User? GetUserByEmail(string email);
    User? GetUserById(string id);
    void AddUser(User user);
    void UpdateUserRole(string userId, string newRole);
    (bool Success, string? Error) AddRoleToUser(string userId, string roleName);
    (bool Success, string? Error) RemoveRoleFromUser(string userId, string roleName);
    List<string> GetAllRoles();
    (bool Success, string? Error) CreateRole(string roleName);
    (bool Success, string? Error) DeleteRole(string roleName);
    void UpdateUserPassword(string userId, string newPasswordHash);
    bool DeleteUser(string userId);

    Cart GetCart(string userId);
    void AddToCart(string userId, int productId, int quantity);
    void UpdateCartItemQuantity(string userId, int productId, int quantity);
    void RemoveFromCart(string userId, int productId);
    void ClearCart(string userId);

    List<Order> GetAllOrders();
    List<Order> GetUserOrders(string userId);
    Order? GetOrderById(string id);
    Order? GetOrderByNumber(string orderNumber);
    // Проверяет остатки, списывает со склада, создает заказ и чистит корзину за один проход под локом
    (bool success, string? error, Order? order) CreateOrderAtomic(
        string userId,
        string customerName,
        string customerPhone,
        string address,
        string paymentMethod,
        string? comment,
        string deliveryMethod = DeliveryMethods.Courier,
        string? promoCode = null);
    void UpdateOrderStatus(string orderId, string newStatus);
    (bool success, string? error) EditOrder(
        string orderId,
        string customerName,
        string customerPhone,
        string shippingAddress,
        string deliveryMethod,
        string paymentMethod,
        string? comment,
        string status);
    (bool success, string? error) CancelOrder(string orderId, string userId, bool isStaff);
    (bool success, string? error) MarkOrderPaid(string orderId, string userId, bool isStaff);
    bool DeleteOrder(string orderId);
    PromoCodeInfo? FindPromoCode(string? code);
    List<PromoCodeInfo> GetAvailablePromoCodes();

    List<Review> GetAllReviews();
    Review? GetReviewById(string reviewId);
    List<Review> GetProductReviews(int productId);
    void AddReview(Review review);
    void ReplyToReview(string reviewId, string moderatorName, string reply);
    bool DeleteReview(string reviewId);

    List<int> GetUserFavoriteProductIds(string userId);
    // Возвращает true если добавили в избранное, false если убрали
    bool ToggleFavorite(string userId, int productId);

    List<int> GetUserComparisonProductIds(string userId);
    // Возвращает true если добавили к сравнению, false если убрали
    bool ToggleComparison(string userId, int productId);
    void ClearComparison(string userId, string? productType = null);

    List<WaitlistItem> GetUserWaitlist(string userId);
    bool AddToWaitlist(string userId, string userEmail, int productId);
    void RemoveFromWaitlist(string userId, int productId);

    List<NotificationItem> GetUserNotifications(string userId);
    void AddNotification(NotificationItem notification);
    void MarkNotificationRead(string userId, string notificationId);
    void MarkNotificationsReadBatch(string userId, List<string> notificationIds);

    List<ChatMessage> GetChatMessages(bool supportOnly = false);
    ChatMessage? GetChatMessageById(string messageId);
    void AddChatMessage(ChatMessage message);
    bool DeleteChatMessage(string messageId);
    bool SetChatMessageResolved(string messageId, bool isResolved);
}

