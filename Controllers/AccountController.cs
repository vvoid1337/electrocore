using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineStore.CQRS;
using OnlineStore.CQRS.Commands;
using OnlineStore.CQRS.Queries;
using OnlineStore.Models.Domain;
using OnlineStore.Models.ViewModels;
using OnlineStore.Services.Storage;

namespace OnlineStore.Controllers;

public class AccountController : BaseController
{
    private readonly IStoreDataService _store;

    public AccountController(IDispatcher dispatcher, IStoreDataService store) : base(dispatcher)
    {
        _store = store;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = _store.GetUserByEmail(model.Email);

        if (user == null || !InMemoryStoreDataService.VerifyPassword(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError("", "Неверный адрес электронной почты или пароль.");
            return View(model);
        }

        await SignInUserAsync(user, model.RememberMe);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Catalog");
    }

    [HttpGet]
    public async Task<IActionResult> QuickLogin(string role = UserRoles.Customer)
    {
        var targetUser = _store.GetAllUsers().FirstOrDefault(u => u.Role == role)
            ?? _store.GetAllUsers().First();

        await SignInUserAsync(targetUser, true);

        TempData["SuccessMessage"] = $"Вы вошли как: {targetUser.FullName} ({targetUser.Role})";

        if (role == UserRoles.Admin || role == UserRoles.Moderator)
        {
            return RedirectToAction("Index", "Admin");
        }

        return RedirectToAction("Index", "Catalog");
    }

    private async Task SignInUserAsync(User user, bool isPersistent)
    {
        // Если гость уже накидал товары в корзину, переносим их в аккаунт при входе
        if (Request.Cookies.TryGetValue("guest_store_id", out var guestId) && !string.IsNullOrEmpty(guestId))
        {
            var guestCart = _store.GetCart(guestId);
            if (guestCart.Items.Count > 0)
            {
                foreach (var item in guestCart.Items)
                {
                    _store.AddToCart(user.Id, item.ProductId, item.Quantity);
                }
                _store.ClearCart(guestId);
            }
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new("Phone", user.Phone)
        };
        foreach (var r in user.GetEffectiveRoles())
        {
            claims.Add(new(ClaimTypes.Role, r));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = isPersistent,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14)
            }
        );
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (success, error, user) = await Dispatcher.SendCommandAsync<RegisterUserCommand, (bool, string?, User?)>(
            new RegisterUserCommand(model.Email, model.Password, model.FullName, model.Phone)
        );

        if (!success || user == null)
        {
            ModelState.AddModelError("", error ?? "Ошибка регистрации.");
            return View(model);
        }

        await SignInUserAsync(user, true);
        TempData["SuccessMessage"] = "Регистрация прошла успешно! Добро пожаловать.";
        return RedirectToAction("Index", "Catalog");
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Админам и модерам пароль через открытую форму не сбрасываем, только обычным покупателям
        var existingUser = _store.GetUserByEmail(model.Email);
        if (existingUser != null && (existingUser.Role == UserRoles.Admin || existingUser.Role == UserRoles.Moderator))
        {
            ModelState.AddModelError("", "Сброс паролей персонала магазина заблокирован в целях безопасности. Обратитесь к системному администратору.");
            return View(model);
        }

        var (success, error) = await Dispatcher.SendCommandAsync<ResetPasswordCommand, (bool, string?)>(
            new ResetPasswordCommand(model.Email, model.NewPassword)
        );

        if (!success)
        {
            ModelState.AddModelError("", error ?? "Не удалось сбросить пароль.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Пароль успешно обновлён! Войдите с новым паролем.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userId = GetCurrentUserId();
        var userDto = await Dispatcher.SendQueryAsync<GetUserByIdQuery, UserDto?>(new GetUserByIdQuery(userId));

        if (userDto == null)
        {
            return RedirectToAction(nameof(Login));
        }

        var orders = await Dispatcher.SendQueryAsync<GetUserOrdersQuery, List<OrderDto>>(new GetUserOrdersQuery(userId));
        var favorites = await Dispatcher.SendQueryAsync<GetFavoritesQuery, List<ProductDto>>(new GetFavoritesQuery(userId));
        var waitlist = await Dispatcher.SendQueryAsync<GetWaitlistQuery, List<ProductDto>>(new GetWaitlistQuery(userId));
        var notifs = await Dispatcher.SendQueryAsync<GetNotificationsQuery, List<NotificationDto>>(new GetNotificationsQuery(userId));

        var model = new ProfileViewModel
        {
            User = userDto,
            Orders = orders,
            Favorites = favorites,
            Waitlist = waitlist,
            Notifications = notifs,
            AvailablePromos = _store.GetAvailablePromoCodes()
        };

        return View(model);
    }

    [HttpGet]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["SuccessMessage"] = "Вы вышли из системы.";
        return RedirectToAction("Index", "Catalog");
    }
}

