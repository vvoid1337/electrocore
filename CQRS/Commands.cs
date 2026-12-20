using OnlineStore.Models.Domain;

namespace OnlineStore.CQRS.Commands;

public record CreateOrderCommand(
    string UserId,
    string CustomerName,
    string CustomerPhone,
    string ShippingAddress,
    string PaymentMethod,
    string? Comment,
    string DeliveryMethod = DeliveryMethods.Courier,
    string? PromoCode = null
) : ICommand;

public record CreateOrderResult(bool Success, string? Error, Order? Order);

public record CancelOrderCommand(string OrderId, string UserId, bool IsStaff) : ICommand;
public record PayOrderCommand(string OrderId, string UserId, bool IsStaff) : ICommand;
public record OrderActionResult(bool Success, string? Error);

public record UpdateProductStockCommand(int ProductId, int NewStockQuantity) : ICommand;
public record UpdateProductStockWithNotificationsCommand(int ProductId, int NewStockQuantity) : ICommand;

public record CreateProductCommand(Product Product) : ICommand;
public record UpdateProductCommand(Product Product) : ICommand;
public record DeleteProductCommand(int ProductId) : ICommand;

public record UpdateOrderStatusCommand(string OrderId, string NewStatus) : ICommand;
public record EditOrderCommand(
    string OrderId,
    string CustomerName,
    string CustomerPhone,
    string ShippingAddress,
    string DeliveryMethod,
    string PaymentMethod,
    string? Comment,
    string Status
) : ICommand;
public record DeleteOrderCommand(string OrderId) : ICommand;

public record AddToCartCommand(string UserId, int ProductId, int Quantity) : ICommand;
public record UpdateCartItemQuantityCommand(string UserId, int ProductId, int Quantity) : ICommand;
public record RemoveFromCartCommand(string UserId, int ProductId) : ICommand;
public record ClearCartCommand(string UserId) : ICommand;

public record ToggleFavoriteCommand(string UserId, int ProductId) : ICommand;
public record ToggleComparisonCommand(string UserId, int ProductId) : ICommand;
public record ClearComparisonCommand(string UserId, string? ProductType = null) : ICommand;

public record AddToWaitlistCommand(string UserId, string UserEmail, int ProductId) : ICommand;
public record RemoveFromWaitlistCommand(string UserId, int ProductId) : ICommand;

public record AddReviewCommand(int ProductId, string UserId, string UserName, int Rating, string Comment) : ICommand;
public record ReplyReviewCommand(string ReviewId, string ModeratorName, string Reply) : ICommand;
public record DeleteReviewCommand(string ReviewId) : ICommand;

public record MarkNotificationReadCommand(string UserId, string NotificationId) : ICommand;
public record MarkNotificationsReadBatchCommand(string UserId, List<string> NotificationIds) : ICommand;

public record UpdateUserRoleCommand(string UserId, string NewRole) : ICommand;
public record AddUserRoleCommand(string UserId, string RoleName) : ICommand;
public record RemoveUserRoleCommand(string UserId, string RoleName) : ICommand;
public record CreateRoleCommand(string RoleName) : ICommand;
public record DeleteRoleCommand(string RoleName) : ICommand;
public record DeleteUserCommand(string UserId) : ICommand;
public record RegisterUserCommand(string Email, string Password, string FullName, string Phone) : ICommand;
public record ResetPasswordCommand(string Email, string NewPassword) : ICommand;

public record SendChatMessageCommand(
    string SenderId,
    string SenderName,
    string SenderRole,
    string Message,
    string? RelatedOrderNumber,
    string? ReplyToMessageId = null
) : ICommand;
public record DeleteChatMessageCommand(string MessageId) : ICommand;
public record ToggleChatMessageResolvedCommand(string MessageId, bool IsResolved) : ICommand;

