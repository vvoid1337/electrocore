using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using OnlineStore.CQRS;
using OnlineStore.CQRS.Commands;
using OnlineStore.Models.Domain;
using OnlineStore.Services.Storage;

namespace OnlineStore.Hubs;

public class ChatHub : Hub
{
    private readonly IDispatcher _dispatcher;
    private readonly IStoreDataService _store;

    public ChatHub(IDispatcher dispatcher, IStoreDataService store)
    {
        _dispatcher = dispatcher;
        _store = store;
    }

    private string? GetUserOrGuestId()
    {
        if (Context.User?.Identity?.IsAuthenticated == true)
        {
            var id = Context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(id)) return id;
        }

        var guestId = Context.GetHttpContext()?.Request.Cookies["guest_store_id"];
        return !string.IsNullOrEmpty(guestId) ? guestId : null;
    }

    // При подключении раскидываем клиента по личной группе (для уведомлений/тикетов) и группе персонала
    public override async Task OnConnectedAsync()
    {
        var uid = GetUserOrGuestId();
        if (!string.IsNullOrEmpty(uid))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{uid}");
        }

        if (Context.User?.IsInRole(UserRoles.Admin) == true || Context.User?.IsInRole(UserRoles.Moderator) == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "Staff");
        }

        await base.OnConnectedAsync();
    }

    public async Task SendMessage(string senderName, string senderRole, string message, string? orderNumber = null, string? replyToMessageId = null)
    {

        // Имя и роль берем с сервера из claims, чтобы с клиента нельзя было прикинуться админом
        string verifiedName;
        string verifiedRole;

        if (Context.User?.Identity?.IsAuthenticated == true)
        {
            verifiedName = Context.User.FindFirst(ClaimTypes.Name)?.Value ?? (!string.IsNullOrWhiteSpace(senderName) ? senderName : "Пользователь");
            verifiedRole = Context.User.FindFirst(ClaimTypes.Role)?.Value ?? UserRoles.Customer;
        }
        else
        {
            verifiedName = !string.IsNullOrWhiteSpace(senderName) ? senderName.Trim() : "Гость";
            verifiedRole = UserRoles.Customer;
        }

        if (string.IsNullOrWhiteSpace(message) || message.Length > 1000)
        {
            return;
        }

        var senderId = GetUserOrGuestId() ?? Context.ConnectionId;
        var chatMsg = await _dispatcher.SendCommandAsync<SendChatMessageCommand, ChatMessage>(
            new SendChatMessageCommand(senderId, verifiedName, verifiedRole, message.Trim(), orderNumber, replyToMessageId)
        );

        var payload = new
        {
            id = chatMsg.Id,
            senderName = chatMsg.SenderName,
            senderRole = chatMsg.SenderRole,
            message = chatMsg.Message,
            relatedOrderNumber = chatMsg.RelatedOrderNumber,
            isSupportTicket = chatMsg.IsSupportTicket,
            isResolved = chatMsg.IsResolved,
            replyToMessageId = chatMsg.ReplyToMessageId,
            replyToAuthor = chatMsg.ReplyToAuthor,
            replyToPreview = chatMsg.ReplyToPreview,
            timestamp = chatMsg.Timestamp.ToLocalTime().ToString("HH:mm")
        };

        // Если сообщение привязано к заказу - шлем только сотрудникам и автору заказа, а не в общий чат
        if (chatMsg.IsSupportTicket && !string.IsNullOrEmpty(chatMsg.RelatedOrderNumber))
        {
            var targets = new HashSet<string> { "Staff", $"user_{senderId}" };
            var order = _store.GetOrderByNumber(chatMsg.RelatedOrderNumber);
            if (order != null && !string.IsNullOrEmpty(order.UserId))
            {
                targets.Add($"user_{order.UserId}");
            }
            await Clients.Groups(targets.ToList()).SendAsync("ReceiveMessage", payload);
        }
        else
        {
            await Clients.All.SendAsync("ReceiveMessage", payload);
        }
    }

    private List<string>? GetTicketTargetGroups(ChatMessage msg)
    {
        if (!msg.IsSupportTicket || string.IsNullOrEmpty(msg.RelatedOrderNumber))
        {
            return null;
        }

        var targets = new HashSet<string> { "Staff" };
        if (!string.IsNullOrEmpty(msg.SenderId))
        {
            targets.Add($"user_{msg.SenderId}");
        }
        var order = _store.GetOrderByNumber(msg.RelatedOrderNumber);
        if (order != null && !string.IsNullOrEmpty(order.UserId))
        {
            targets.Add($"user_{order.UserId}");
        }
        return targets.ToList();
    }

    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Moderator}")]
    public async Task DeleteMessage(string messageId)
    {
        if (string.IsNullOrWhiteSpace(messageId)) return;

        var existing = _store.GetChatMessageById(messageId);
        if (existing == null) return;

        var targets = GetTicketTargetGroups(existing);
        var deleted = await _dispatcher.SendCommandAsync<DeleteChatMessageCommand, bool>(
            new DeleteChatMessageCommand(messageId)
        );

        if (deleted)
        {
            if (targets != null)
                await Clients.Groups(targets).SendAsync("MessageDeleted", messageId);
            else
                await Clients.All.SendAsync("MessageDeleted", messageId);
        }
    }

    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Moderator}")]
    public async Task ToggleTicketResolved(string messageId, bool isResolved)
    {
        if (string.IsNullOrWhiteSpace(messageId)) return;

        var existing = _store.GetChatMessageById(messageId);
        if (existing == null) return;

        var updated = await _dispatcher.SendCommandAsync<ToggleChatMessageResolvedCommand, bool>(
            new ToggleChatMessageResolvedCommand(messageId, isResolved)
        );

        if (updated)
        {
            var targets = GetTicketTargetGroups(existing);
            if (targets != null)
                await Clients.Groups(targets).SendAsync("MessageResolvedUpdated", new { id = messageId, isResolved });
            else
                await Clients.All.SendAsync("MessageResolvedUpdated", new { id = messageId, isResolved });
        }
    }

    public async Task SendTyping()
    {
        var userName = Context.User?.Identity?.IsAuthenticated == true
            ? (Context.User.FindFirst(ClaimTypes.Name)?.Value ?? "Пользователь")
            : "Гость";
        var role = Context.User?.FindFirst(ClaimTypes.Role)?.Value ?? UserRoles.Customer;

        await Clients.Others.SendAsync("UserTyping", new { userName, role });
    }

    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Moderator}")]
    public async Task NotifyOrderStatusChanged(string orderNumber, string newStatus)
    {
        await Clients.All.SendAsync("OrderStatusUpdated", new
        {
            orderNumber,
            newStatus
        });
    }
}
