using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using OnlineStore.CQRS;

namespace OnlineStore.Controllers;

public abstract class BaseController : Controller
{
    protected readonly IDispatcher Dispatcher;

    protected BaseController(IDispatcher dispatcher)
    {
        Dispatcher = dispatcher;
    }

    // Если пользователь залогинен - берем его Id из claims.
    // Если гость - выдаем временный id и сохраняем в куку, чтобы корзина и избранное не терялись
    protected string GetCurrentUserId()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var id = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(id)) return id;
        }

        if (Request.Cookies.TryGetValue("guest_store_id", out var guestId) && !string.IsNullOrEmpty(guestId))
        {
            return guestId;
        }

        guestId = "guest_" + Guid.NewGuid().ToString("N")[..12];
        Response.Cookies.Append("guest_store_id", guestId, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddDays(30),
            HttpOnly = true,
            SameSite = SameSiteMode.Lax
        });

        return guestId;
    }

    protected string GetCurrentUserName()
    {
        return User.Identity?.IsAuthenticated == true 
            ? (User.FindFirst(ClaimTypes.Name)?.Value ?? "Пользователь") 
            : "Гость";
    }

    protected string GetCurrentUserRole()
    {
        return User.FindFirst(ClaimTypes.Role)?.Value ?? "Customer";
    }
}

