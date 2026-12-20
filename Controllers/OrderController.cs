using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using OnlineStore.CQRS;
using OnlineStore.CQRS.Commands;
using OnlineStore.CQRS.Queries;
using OnlineStore.Hubs;
using OnlineStore.Models.Domain;
using OnlineStore.Models.ViewModels;
using OnlineStore.Services.Storage;

namespace OnlineStore.Controllers;

public class OrderController : BaseController
{
    private readonly IStoreDataService _store;
    private readonly IHubContext<ChatHub> _hubContext;

    public OrderController(IDispatcher dispatcher, IStoreDataService store, IHubContext<ChatHub> hubContext) : base(dispatcher)
    {
        _store = store;
        _hubContext = hubContext;
    }

    [HttpGet]
    public async Task<IActionResult> Checkout(string? promo = null)
    {
        var userId = GetCurrentUserId();
        var cart = await Dispatcher.SendQueryAsync<GetCartQuery, CartDto>(new GetCartQuery(userId));

        if (cart.Items.Count == 0)
        {
            TempData["ErrorMessage"] = "Ваша корзина пуста. Добавьте товары перед оформлением заказа.";
            return RedirectToAction("Index", "Cart");
        }

        var model = new CheckoutViewModel
        {
            Cart = cart,
            CustomerName = GetCurrentUserName() != "Гость" ? GetCurrentUserName() : string.Empty,
            CustomerPhone = User.FindFirst("Phone")?.Value ?? string.Empty,
            PromoCode = promo
        };

        ViewBag.AvailablePromos = _store.GetAvailablePromoCodes();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        var userId = GetCurrentUserId();
        var cart = await Dispatcher.SendQueryAsync<GetCartQuery, CartDto>(new GetCartQuery(userId));
        ViewBag.AvailablePromos = _store.GetAvailablePromoCodes();

        if (cart.Items.Count == 0)
        {
            ModelState.AddModelError("", "Ваша корзина пуста.");
            model.Cart = cart;
            return View(model);
        }

        // При самовывозе поле адреса на форме скрыто, поэтому подставляем адрес пункта выдачи вручную
        if (model.DeliveryMethod == DeliveryMethods.Pickup && string.IsNullOrWhiteSpace(model.ShippingAddress))
        {
            model.ShippingAddress = "Пункт выдачи ELECTROCORE (Москва, Пресненская наб., 12)";
            ModelState.Remove(nameof(model.ShippingAddress));
        }

        if (!string.IsNullOrWhiteSpace(model.PromoCode))
        {
            var promo = _store.FindPromoCode(model.PromoCode);
            if (promo == null)
            {
                ModelState.AddModelError(nameof(model.PromoCode), $"Промокод «{model.PromoCode.Trim()}» не найден.");
            }
            else if (cart.TotalAmount < promo.MinOrderAmount)
            {
                ModelState.AddModelError(nameof(model.PromoCode), $"Промокод {promo.Code} действует при заказе от {promo.MinOrderAmount:N0} ₽.");
            }
        }

        if (!ModelState.IsValid)
        {
            model.Cart = cart;
            return View(model);
        }

        // Атомарно списываем остатки, создаем заказ и чистим корзину через CQRS-команду
        var result = await Dispatcher.SendCommandAsync<CreateOrderCommand, CreateOrderResult>(
            new CreateOrderCommand(
                userId,
                model.CustomerName,
                model.CustomerPhone,
                model.ShippingAddress,
                model.PaymentMethod,
                model.Comment,
                model.DeliveryMethod,
                model.PromoCode
            )
        );

        if (!result.Success || result.Order == null)
        {
            ModelState.AddModelError("", result.Error ?? "Ошибка при создании заказа. Попробуйте еще раз.");
            model.Cart = cart;
            return View(model);
        }

        // Сразу пушим уведомление админам и модераторам через SignalR
        await _hubContext.Clients.Group("Staff").SendAsync("NewOrderCreated", new
        {
            orderNumber = result.Order.OrderNumber,
            customerName = result.Order.CustomerName,
            totalAmount = result.Order.TotalAmount
        });

        // Если выбрана онлайн-оплата или СБП, ведем на страницу имитации оплаты
        if (result.Order.PaymentMethod.Contains("онлайн", StringComparison.OrdinalIgnoreCase) ||
            result.Order.PaymentMethod.Contains("СБП", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction(nameof(Payment), new { orderId = result.Order.Id });
        }

        TempData["SuccessMessage"] = $"Заказ {result.Order.OrderNumber} успешно оформлен!";
        return RedirectToAction(nameof(Success), new { orderId = result.Order.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Payment(string orderId)
    {
        var order = await Dispatcher.SendQueryAsync<GetOrderByIdQuery, OrderDto?>(new GetOrderByIdQuery(orderId));
        if (order == null) return RedirectToAction("Index", "Catalog");

        var currentUserId = GetCurrentUserId();
        var isStaff = User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.Moderator);
        if (order.UserId != currentUserId && !isStaff) return Forbid();

        if (order.Status != OrderStatus.New)
        {
            return RedirectToAction(nameof(Success), new { orderId = order.Id });
        }

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPayment(string orderId)
    {
        var currentUserId = GetCurrentUserId();
        var isStaff = User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.Moderator);

        var res = await Dispatcher.SendCommandAsync<PayOrderCommand, OrderActionResult>(
            new PayOrderCommand(orderId, currentUserId, isStaff)
        );

        if (!res.Success)
        {
            TempData["ErrorMessage"] = res.Error ?? "Не удалось подтвердить оплату.";
            return RedirectToAction(nameof(Details), new { id = orderId });
        }

        var order = await Dispatcher.SendQueryAsync<GetOrderByIdQuery, OrderDto?>(new GetOrderByIdQuery(orderId));
        if (order != null)
        {
            await _hubContext.Clients.Group($"user_{order.UserId}").SendAsync("OrderStatusUpdated", new
            {
                orderId = order.Id,
                orderNumber = order.OrderNumber,
                newStatus = order.Status,
                userId = order.UserId
            });
        }

        TempData["SuccessMessage"] = $"Оплата заказа {order?.OrderNumber} успешно проведена!";
        return RedirectToAction(nameof(Success), new { orderId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(string id)
    {
        var currentUserId = GetCurrentUserId();
        var isStaff = User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.Moderator);

        var res = await Dispatcher.SendCommandAsync<CancelOrderCommand, OrderActionResult>(
            new CancelOrderCommand(id, currentUserId, isStaff)
        );

        if (!res.Success)
        {
            TempData["ErrorMessage"] = res.Error ?? "Не удалось отменить заказ.";
        }
        else
        {
            var order = await Dispatcher.SendQueryAsync<GetOrderByIdQuery, OrderDto?>(new GetOrderByIdQuery(id));
            if (order != null)
            {
                await _hubContext.Clients.Group("Staff").SendAsync("OrderStatusUpdated", new
                {
                    orderId = order.Id,
                    orderNumber = order.OrderNumber,
                    newStatus = order.Status,
                    userId = order.UserId
                });
            }
            TempData["SuccessMessage"] = "Заказ отменён, товары возвращены на склад.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Repeat(string id)
    {
        var order = await Dispatcher.SendQueryAsync<GetOrderByIdQuery, OrderDto?>(new GetOrderByIdQuery(id));
        if (order == null) return NotFound("Заказ не найден");

        var currentUserId = GetCurrentUserId();
        var isStaff = User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.Moderator);
        if (order.UserId != currentUserId && !isStaff) return Forbid();

        int addedCount = 0;
        var skippedNames = new List<string>();

        foreach (var item in order.Items)
        {
            var product = _store.GetProductById(item.ProductId);
            if (product != null && !product.IsOutOfStock)
            {
                await Dispatcher.SendCommandAsync<AddToCartCommand, Cart>(
                    new AddToCartCommand(currentUserId, item.ProductId, Math.Min(item.Quantity, product.StockQuantity))
                );
                addedCount++;
            }
            else
            {
                skippedNames.Add(item.ProductName);
            }
        }

        if (addedCount == 0)
        {
            TempData["ErrorMessage"] = "Товары из этого заказа сейчас отсутствуют на складе.";
            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["SuccessMessage"] = skippedNames.Count > 0
            ? $"В корзину добавлены доступные позиции ({addedCount}). Нет в наличии: {string.Join(", ", skippedNames)}."
            : "Все товары из заказа добавлены в корзину!";

        return RedirectToAction("Index", "Cart");
    }

    [HttpGet]
    public async Task<IActionResult> Success(string orderId)
    {
        var order = await Dispatcher.SendQueryAsync<GetOrderByIdQuery, OrderDto?>(new GetOrderByIdQuery(orderId));
        if (order == null)
        {
            return RedirectToAction("Index", "Catalog");
        }

        var currentUserId = GetCurrentUserId();
        var isStaff = User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.Moderator);
        if (order.UserId != currentUserId && !isStaff)
        {
            return Forbid();
        }

        return View(order);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        var order = await Dispatcher.SendQueryAsync<GetOrderByIdQuery, OrderDto?>(new GetOrderByIdQuery(id));
        if (order == null)
        {
            return NotFound("Заказ не найден");
        }

        var currentUserId = GetCurrentUserId();
        var isStaff = User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.Moderator);

        if (order.UserId != currentUserId && !isStaff)
        {
            return Forbid();
        }

        return View(order);
    }

    [Microsoft.AspNetCore.Authorization.Authorize]
    [HttpGet]
    public async Task<IActionResult> MyOrders()
    {
        var userId = GetCurrentUserId();
        var orders = await Dispatcher.SendQueryAsync<GetUserOrdersQuery, List<OrderDto>>(
            new GetUserOrdersQuery(userId)
        );
        return View(orders);
    }
}

