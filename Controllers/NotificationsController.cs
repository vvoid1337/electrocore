using Microsoft.AspNetCore.Mvc;
using OnlineStore.CQRS;
using OnlineStore.CQRS.Commands;
using OnlineStore.CQRS.Queries;
using OnlineStore.Models.Domain;

namespace OnlineStore.Controllers;

public class NotificationsController : BaseController
{
    public NotificationsController(IDispatcher dispatcher) : base(dispatcher)
    {
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetCurrentUserId();
        var notifications = await Dispatcher.SendQueryAsync<GetNotificationsQuery, List<NotificationDto>>(
            new GetNotificationsQuery(userId)
        );
        return View(notifications);
    }

    [HttpGet]
    public async Task<IActionResult> GetUnreadCount()
    {
        var userId = GetCurrentUserId();
        var count = await Dispatcher.SendQueryAsync<GetUnreadNotificationsCountQuery, int>(
            new GetUnreadNotificationsCountQuery(userId)
        );
        return Json(new { count });
    }

    // Прочтение одного уведомления по кнопке без перезагрузки
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(string id)
    {
        var userId = GetCurrentUserId();
        await Dispatcher.SendCommandAsync<MarkNotificationReadCommand, bool>(
            new MarkNotificationReadCommand(userId, id)
        );

        var count = await Dispatcher.SendQueryAsync<GetUnreadNotificationsCountQuery, int>(
            new GetUnreadNotificationsCountQuery(userId)
        );

        return Json(new { success = true, unreadCount = count });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkBatchAsRead(List<string> ids)
    {
        if (ids != null && ids.Count > 0)
        {
            var userId = GetCurrentUserId();
            await Dispatcher.SendCommandAsync<MarkNotificationsReadBatchCommand, bool>(
                new MarkNotificationsReadBatchCommand(userId, ids)
            );
            TempData["SuccessMessage"] = $"Отмечено прочитанными уведомлений: {ids.Count}";
        }

        return RedirectToAction(nameof(Index));
    }
}

