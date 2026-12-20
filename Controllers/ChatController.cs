using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using OnlineStore.CQRS;
using OnlineStore.CQRS.Commands;
using OnlineStore.CQRS.Queries;
using OnlineStore.Hubs;
using OnlineStore.Models.Domain;
using OnlineStore.Services.Storage;

namespace OnlineStore.Controllers;

public class ChatController : BaseController
{
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly IStoreDataService _store;

    public ChatController(IDispatcher dispatcher, IHubContext<ChatHub> hubContext, IStoreDataService store) : base(dispatcher)
    {
        _hubContext = hubContext;
        _store = store;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? order = null)
    {
        var allMessages = await Dispatcher.SendQueryAsync<GetChatMessagesQuery, List<ChatMessageDto>>(
            new GetChatMessagesQuery()
        );

        var isStaff = User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.Moderator);
        var userId = GetCurrentUserId();

        var selectableOrders = isStaff
            ? await Dispatcher.SendQueryAsync<GetAllOrdersQuery, List<OrderDto>>(new GetAllOrdersQuery())
            : await Dispatcher.SendQueryAsync<GetUserOrdersQuery, List<OrderDto>>(new GetUserOrdersQuery(userId));

        // Обычный юзер видит только общий чат и свои тикеты по заказам (чужие заказы скрываем)
        var visibleMessages = isStaff
            ? allMessages
            : allMessages.Where(m =>
            {
                if (!m.IsSupportTicket) return true;
                if (m.SenderId == userId) return true;
                return !string.IsNullOrEmpty(m.RelatedOrderNumber) &&
                       selectableOrders.Any(o => o.OrderNumber.Equals(m.RelatedOrderNumber, StringComparison.OrdinalIgnoreCase));
            }).ToList();

        ViewBag.UserOrders = selectableOrders;
        ViewBag.IsStaff = isStaff;
        ViewBag.InitialOrder = order;
        ViewBag.CurrentUserName = GetCurrentUserName();
        ViewBag.CurrentUserRole = GetCurrentUserRole();

        return View(visibleMessages);
    }

    // Резервная отправка сообщения по HTTP, если SignalR-сокет отвалился
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendMessageAjax([FromBody] ChatMessageRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > 1000)
        {
            return BadRequest("Сообщение не может быть пустым или длиннее 1000 символов");
        }

        var userId = GetCurrentUserId();
        var userName = GetCurrentUserName();
        var userRole = GetCurrentUserRole();

        var msg = await Dispatcher.SendCommandAsync<SendChatMessageCommand, ChatMessage>(
            new SendChatMessageCommand(userId, userName, userRole, request.Message.Trim(), request.RelatedOrderNumber, request.ReplyToMessageId)
        );

        var payload = new
        {
            id = msg.Id,
            senderName = msg.SenderName,
            senderRole = msg.SenderRole,
            message = msg.Message,
            relatedOrderNumber = msg.RelatedOrderNumber,
            isSupportTicket = msg.IsSupportTicket,
            isResolved = msg.IsResolved,
            replyToMessageId = msg.ReplyToMessageId,
            replyToAuthor = msg.ReplyToAuthor,
            replyToPreview = msg.ReplyToPreview,
            timestamp = msg.Timestamp.ToLocalTime().ToString("HH:mm")
        };

        if (msg.IsSupportTicket && !string.IsNullOrEmpty(msg.RelatedOrderNumber))
        {
            var targets = new HashSet<string> { "Staff", $"user_{userId}" };
            var order = _store.GetOrderByNumber(msg.RelatedOrderNumber);
            if (order != null && !string.IsNullOrEmpty(order.UserId))
            {
                targets.Add($"user_{order.UserId}");
            }
            await _hubContext.Clients.Groups(targets.ToList()).SendAsync("ReceiveMessage", payload);
        }
        else
        {
            await _hubContext.Clients.All.SendAsync("ReceiveMessage", payload);
        }

        return Json(new
        {
            success = true,
            payload.id,
            payload.senderName,
            payload.senderRole,
            payload.message,
            payload.relatedOrderNumber,
            payload.isSupportTicket,
            payload.isResolved,
            payload.replyToMessageId,
            payload.replyToAuthor,
            payload.replyToPreview,
            payload.timestamp
        });
    }

    private List<string>? GetTicketTargetGroups(ChatMessage msg)
    {
        if (!msg.IsSupportTicket || string.IsNullOrEmpty(msg.RelatedOrderNumber))
            return null;

        var targets = new HashSet<string> { "Staff" };
        if (!string.IsNullOrEmpty(msg.SenderId))
            targets.Add($"user_{msg.SenderId}");
        var order = _store.GetOrderByNumber(msg.RelatedOrderNumber);
        if (order != null && !string.IsNullOrEmpty(order.UserId))
            targets.Add($"user_{order.UserId}");
        return targets.ToList();
    }

    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Moderator}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMessageAjax(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();

        var existing = _store.GetChatMessageById(id);
        var targets = existing != null ? GetTicketTargetGroups(existing) : null;

        var deleted = await Dispatcher.SendCommandAsync<DeleteChatMessageCommand, bool>(new DeleteChatMessageCommand(id));
        if (deleted)
        {
            if (targets != null)
                await _hubContext.Clients.Groups(targets).SendAsync("MessageDeleted", id);
            else
                await _hubContext.Clients.All.SendAsync("MessageDeleted", id);
        }
        return Json(new { success = deleted });
    }

    [Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Moderator}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleResolvedAjax(string id, bool isResolved)
    {
        if (string.IsNullOrWhiteSpace(id)) return BadRequest();

        var existing = _store.GetChatMessageById(id);
        var targets = existing != null ? GetTicketTargetGroups(existing) : null;

        var updated = await Dispatcher.SendCommandAsync<ToggleChatMessageResolvedCommand, bool>(
            new ToggleChatMessageResolvedCommand(id, isResolved)
        );
        if (updated)
        {
            if (targets != null)
                await _hubContext.Clients.Groups(targets).SendAsync("MessageResolvedUpdated", new { id, isResolved });
            else
                await _hubContext.Clients.All.SendAsync("MessageResolvedUpdated", new { id, isResolved });
        }
        return Json(new { success = updated, isResolved });
    }

    public class ChatMessageRequest
    {
        public string Message { get; set; } = string.Empty;
        public string? RelatedOrderNumber { get; set; }
        public string? ReplyToMessageId { get; set; }
    }
}
