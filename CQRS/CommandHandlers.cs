using OnlineStore.CQRS.Commands;
using OnlineStore.Models.Domain;
using OnlineStore.Services.Storage;

namespace OnlineStore.CQRS.Handlers;

public class CreateOrderCommandHandler : ICommandHandler<CreateOrderCommand, CreateOrderResult>
{
    private readonly IStoreDataService _store;

    public CreateOrderCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<CreateOrderResult> HandleAsync(CreateOrderCommand cmd, CancellationToken cancellationToken = default)
    {
        var (success, error, order) = _store.CreateOrderAtomic(
            cmd.UserId,
            cmd.CustomerName,
            cmd.CustomerPhone,
            cmd.ShippingAddress,
            cmd.PaymentMethod,
            cmd.Comment,
            cmd.DeliveryMethod,
            cmd.PromoCode
        );
        return Task.FromResult(new CreateOrderResult(success, error, order));
    }
}

public class CancelOrderCommandHandler : ICommandHandler<CancelOrderCommand, OrderActionResult>
{
    private readonly IStoreDataService _store;

    public CancelOrderCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<OrderActionResult> HandleAsync(CancelOrderCommand cmd, CancellationToken cancellationToken = default)
    {
        var (success, error) = _store.CancelOrder(cmd.OrderId, cmd.UserId, cmd.IsStaff);
        return Task.FromResult(new OrderActionResult(success, error));
    }
}

public class PayOrderCommandHandler : ICommandHandler<PayOrderCommand, OrderActionResult>
{
    private readonly IStoreDataService _store;

    public PayOrderCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<OrderActionResult> HandleAsync(PayOrderCommand cmd, CancellationToken cancellationToken = default)
    {
        var (success, error) = _store.MarkOrderPaid(cmd.OrderId, cmd.UserId, cmd.IsStaff);
        return Task.FromResult(new OrderActionResult(success, error));
    }
}

public class UpdateProductStockCommandHandler :
    ICommandHandler<UpdateProductStockCommand, bool>,
    ICommandHandler<UpdateProductStockWithNotificationsCommand, List<string>>
{
    private readonly IStoreDataService _store;

    public UpdateProductStockCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<bool> HandleAsync(UpdateProductStockCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.UpdateProductStock(cmd.ProductId, cmd.NewStockQuantity);
        return Task.FromResult(true);
    }

    public Task<List<string>> HandleAsync(UpdateProductStockWithNotificationsCommand cmd, CancellationToken cancellationToken = default)
    {
        var notified = _store.UpdateProductStockWithNotifications(cmd.ProductId, cmd.NewStockQuantity);
        return Task.FromResult(notified);
    }
}

public class CreateProductCommandHandler : ICommandHandler<CreateProductCommand, Product>
{
    private readonly IStoreDataService _store;

    public CreateProductCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<Product> HandleAsync(CreateProductCommand cmd, CancellationToken cancellationToken = default)
    {
        var created = _store.AddProduct(cmd.Product);
        return Task.FromResult(created);
    }
}

public class UpdateProductCommandHandler : ICommandHandler<UpdateProductCommand, bool>
{
    private readonly IStoreDataService _store;

    public UpdateProductCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<bool> HandleAsync(UpdateProductCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.UpdateProduct(cmd.Product);
        return Task.FromResult(true);
    }
}

public class DeleteProductCommandHandler : ICommandHandler<DeleteProductCommand, bool>
{
    private readonly IStoreDataService _store;

    public DeleteProductCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<bool> HandleAsync(DeleteProductCommand cmd, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.DeleteProduct(cmd.ProductId));
    }
}

public class UpdateOrderStatusCommandHandler : ICommandHandler<UpdateOrderStatusCommand, bool>
{
    private readonly IStoreDataService _store;

    public UpdateOrderStatusCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<bool> HandleAsync(UpdateOrderStatusCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.UpdateOrderStatus(cmd.OrderId, cmd.NewStatus);
        return Task.FromResult(true);
    }
}

public class EditOrderCommandHandler : ICommandHandler<EditOrderCommand, OrderActionResult>
{
    private readonly IStoreDataService _store;

    public EditOrderCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<OrderActionResult> HandleAsync(EditOrderCommand cmd, CancellationToken cancellationToken = default)
    {
        var (success, error) = _store.EditOrder(
            cmd.OrderId,
            cmd.CustomerName,
            cmd.CustomerPhone,
            cmd.ShippingAddress,
            cmd.DeliveryMethod,
            cmd.PaymentMethod,
            cmd.Comment,
            cmd.Status
        );
        return Task.FromResult(new OrderActionResult(success, error));
    }
}

public class DeleteOrderCommandHandler : ICommandHandler<DeleteOrderCommand, bool>
{
    private readonly IStoreDataService _store;

    public DeleteOrderCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<bool> HandleAsync(DeleteOrderCommand cmd, CancellationToken cancellationToken = default)
    {
        var result = _store.DeleteOrder(cmd.OrderId);
        return Task.FromResult(result);
    }
}

public class CartCommandHandlers :
    ICommandHandler<AddToCartCommand, Cart>,
    ICommandHandler<UpdateCartItemQuantityCommand, Cart>,
    ICommandHandler<RemoveFromCartCommand, Cart>,
    ICommandHandler<ClearCartCommand, Cart>
{
    private readonly IStoreDataService _store;

    public CartCommandHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<Cart> HandleAsync(AddToCartCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.AddToCart(cmd.UserId, cmd.ProductId, cmd.Quantity);
        return Task.FromResult(_store.GetCart(cmd.UserId));
    }

    public Task<Cart> HandleAsync(UpdateCartItemQuantityCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.UpdateCartItemQuantity(cmd.UserId, cmd.ProductId, cmd.Quantity);
        return Task.FromResult(_store.GetCart(cmd.UserId));
    }

    public Task<Cart> HandleAsync(RemoveFromCartCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.RemoveFromCart(cmd.UserId, cmd.ProductId);
        return Task.FromResult(_store.GetCart(cmd.UserId));
    }

    public Task<Cart> HandleAsync(ClearCartCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.ClearCart(cmd.UserId);
        return Task.FromResult(_store.GetCart(cmd.UserId));
    }
}

public class ToggleFavoriteCommandHandler : ICommandHandler<ToggleFavoriteCommand, bool>
{
    private readonly IStoreDataService _store;

    public ToggleFavoriteCommandHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<bool> HandleAsync(ToggleFavoriteCommand cmd, CancellationToken cancellationToken = default)
    {
        var isNowFavorite = _store.ToggleFavorite(cmd.UserId, cmd.ProductId);
        return Task.FromResult(isNowFavorite);
    }
}

public class ComparisonCommandHandlers :
    ICommandHandler<ToggleComparisonCommand, bool>,
    ICommandHandler<ClearComparisonCommand, bool>
{
    private readonly IStoreDataService _store;

    public ComparisonCommandHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<bool> HandleAsync(ToggleComparisonCommand cmd, CancellationToken cancellationToken = default)
    {
        var inComparison = _store.ToggleComparison(cmd.UserId, cmd.ProductId);
        return Task.FromResult(inComparison);
    }

    public Task<bool> HandleAsync(ClearComparisonCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.ClearComparison(cmd.UserId, cmd.ProductType);
        return Task.FromResult(true);
    }
}

public class WaitlistCommandHandlers :
    ICommandHandler<AddToWaitlistCommand, bool>,
    ICommandHandler<RemoveFromWaitlistCommand, bool>
{
    private readonly IStoreDataService _store;

    public WaitlistCommandHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<bool> HandleAsync(AddToWaitlistCommand cmd, CancellationToken cancellationToken = default)
    {
        var added = _store.AddToWaitlist(cmd.UserId, cmd.UserEmail, cmd.ProductId);
        return Task.FromResult(added);
    }

    public Task<bool> HandleAsync(RemoveFromWaitlistCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.RemoveFromWaitlist(cmd.UserId, cmd.ProductId);
        return Task.FromResult(true);
    }
}

public class ReviewCommandHandlers :
    ICommandHandler<AddReviewCommand, Review>,
    ICommandHandler<ReplyReviewCommand, bool>,
    ICommandHandler<DeleteReviewCommand, bool>
{
    private readonly IStoreDataService _store;

    public ReviewCommandHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<Review> HandleAsync(AddReviewCommand cmd, CancellationToken cancellationToken = default)
    {
        var rev = new Review
        {
            ProductId = cmd.ProductId,
            UserId = cmd.UserId,
            UserName = cmd.UserName,
            Rating = Math.Clamp(cmd.Rating, 1, 5),
            Comment = cmd.Comment,
            CreatedAt = DateTime.UtcNow
        };
        _store.AddReview(rev);
        return Task.FromResult(rev);
    }

    public Task<bool> HandleAsync(ReplyReviewCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.ReplyToReview(cmd.ReviewId, cmd.ModeratorName, cmd.Reply);
        return Task.FromResult(true);
    }

    public Task<bool> HandleAsync(DeleteReviewCommand cmd, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.DeleteReview(cmd.ReviewId));
    }
}

public class NotificationCommandHandlers :
    ICommandHandler<MarkNotificationReadCommand, bool>,
    ICommandHandler<MarkNotificationsReadBatchCommand, bool>
{
    private readonly IStoreDataService _store;

    public NotificationCommandHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<bool> HandleAsync(MarkNotificationReadCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.MarkNotificationRead(cmd.UserId, cmd.NotificationId);
        return Task.FromResult(true);
    }

    public Task<bool> HandleAsync(MarkNotificationsReadBatchCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.MarkNotificationsReadBatch(cmd.UserId, cmd.NotificationIds);
        return Task.FromResult(true);
    }
}

public class UserCommandHandlers :
    ICommandHandler<UpdateUserRoleCommand, bool>,
    ICommandHandler<AddUserRoleCommand, (bool Success, string? Error)>,
    ICommandHandler<RemoveUserRoleCommand, (bool Success, string? Error)>,
    ICommandHandler<CreateRoleCommand, (bool Success, string? Error)>,
    ICommandHandler<DeleteRoleCommand, (bool Success, string? Error)>,
    ICommandHandler<DeleteUserCommand, bool>,
    ICommandHandler<RegisterUserCommand, (bool Success, string? Error, User? User)>,
    ICommandHandler<ResetPasswordCommand, (bool Success, string? Error)>
{
    private readonly IStoreDataService _store;

    public UserCommandHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<bool> HandleAsync(UpdateUserRoleCommand cmd, CancellationToken cancellationToken = default)
    {
        _store.UpdateUserRole(cmd.UserId, cmd.NewRole);
        return Task.FromResult(true);
    }

    public Task<(bool Success, string? Error)> HandleAsync(AddUserRoleCommand cmd, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.AddRoleToUser(cmd.UserId, cmd.RoleName));
    }

    public Task<(bool Success, string? Error)> HandleAsync(RemoveUserRoleCommand cmd, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.RemoveRoleFromUser(cmd.UserId, cmd.RoleName));
    }

    public Task<(bool Success, string? Error)> HandleAsync(CreateRoleCommand cmd, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.CreateRole(cmd.RoleName));
    }

    public Task<(bool Success, string? Error)> HandleAsync(DeleteRoleCommand cmd, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.DeleteRole(cmd.RoleName));
    }

    public Task<bool> HandleAsync(DeleteUserCommand cmd, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.DeleteUser(cmd.UserId));
    }

    public Task<(bool Success, string? Error, User? User)> HandleAsync(RegisterUserCommand cmd, CancellationToken cancellationToken = default)
    {
        var cleanEmail = cmd.Email.Trim();
        var cleanFullName = cmd.FullName.Trim();
        var cleanPhone = cmd.Phone.Trim();

        var existing = _store.GetUserByEmail(cleanEmail);
        if (existing != null)
        {
            return Task.FromResult<(bool, string?, User?)>((false, "Пользователь с таким адресом Email уже зарегистрирован.", null));
        }

        var newUser = new User
        {
            Email = cleanEmail,
            PasswordHash = InMemoryStoreDataService.HashPassword(cmd.Password),
            FullName = cleanFullName,
            Phone = cleanPhone,
            Role = UserRoles.Customer,
            CreatedAt = DateTime.UtcNow
        };

        _store.AddUser(newUser);

        _store.AddNotification(new NotificationItem
        {
            UserId = newUser.Id,
            Title = "Добро пожаловать в ElectroCore!",
            Message = "Спасибо за регистрацию. Вам доступны скидки, персональные рекомендации и онлайн-поддержка.",
            LinkUrl = "/Catalog"
        });

        return Task.FromResult<(bool, string?, User?)>((true, null, newUser));
    }

    public Task<(bool Success, string? Error)> HandleAsync(ResetPasswordCommand cmd, CancellationToken cancellationToken = default)
    {
        var user = _store.GetUserByEmail(cmd.Email);
        if (user == null)
        {
            return Task.FromResult<(bool Success, string? Error)>((false, "Пользователь с таким Email не найден."));
        }

        var newHash = InMemoryStoreDataService.HashPassword(cmd.NewPassword);
        _store.UpdateUserPassword(user.Id, newHash);

        _store.AddNotification(new NotificationItem
        {
            UserId = user.Id,
            Title = "Пароль успешно изменён",
            Message = "Ваш пароль был успешно сброшен. Если это были не вы, срочно свяжитесь с поддержкой.",
            LinkUrl = "/Account/Profile"
        });

        return Task.FromResult<(bool Success, string? Error)>((true, null));
    }
}

public class ChatCommandHandlers :
    ICommandHandler<SendChatMessageCommand, ChatMessage>,
    ICommandHandler<DeleteChatMessageCommand, bool>,
    ICommandHandler<ToggleChatMessageResolvedCommand, bool>
{
    private readonly IStoreDataService _store;

    public ChatCommandHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<ChatMessage> HandleAsync(SendChatMessageCommand cmd, CancellationToken cancellationToken = default)
    {
        string? replyAuthor = null;
        string? replyPreview = null;
        if (!string.IsNullOrEmpty(cmd.ReplyToMessageId))
        {
            var parent = _store.GetChatMessageById(cmd.ReplyToMessageId);
            if (parent != null)
            {
                replyAuthor = parent.SenderName;
                replyPreview = parent.Message.Length > 80 ? parent.Message[..80] + "…" : parent.Message;
            }
        }

        var msg = new ChatMessage
        {
            SenderId = cmd.SenderId,
            SenderName = cmd.SenderName,
            SenderRole = cmd.SenderRole,
            Message = cmd.Message,
            RelatedOrderNumber = string.IsNullOrWhiteSpace(cmd.RelatedOrderNumber) ? null : cmd.RelatedOrderNumber.Trim(),
            ReplyToMessageId = cmd.ReplyToMessageId,
            ReplyToAuthor = replyAuthor,
            ReplyToPreview = replyPreview,
            Timestamp = DateTime.UtcNow
        };
        _store.AddChatMessage(msg);
        return Task.FromResult(msg);
    }

    public Task<bool> HandleAsync(DeleteChatMessageCommand cmd, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.DeleteChatMessage(cmd.MessageId));
    }

    public Task<bool> HandleAsync(ToggleChatMessageResolvedCommand cmd, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.SetChatMessageResolved(cmd.MessageId, cmd.IsResolved));
    }
}
