using Microsoft.AspNetCore.Mvc;
using OnlineStore.CQRS;
using OnlineStore.CQRS.Commands;
using OnlineStore.CQRS.Queries;
using OnlineStore.Models.Domain;
using OnlineStore.Services.Storage;

namespace OnlineStore.Controllers;

public class CartController : BaseController
{
    private readonly IStoreDataService _store;

    public CartController(IDispatcher dispatcher, IStoreDataService store) : base(dispatcher)
    {
        _store = store;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetCurrentUserId();
        var cart = await Dispatcher.SendQueryAsync<GetCartQuery, CartDto>(new GetCartQuery(userId));
        return View(cart);
    }

    // Добавление в корзину без перезагрузки, с проверкой реального остатка на складе
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int id, int quantity = 1)
    {
        var product = _store.GetProductById(id);
        if (product == null)
        {
            return Json(new { success = false, message = "Товар не найден." });
        }

        if (product.IsOutOfStock)
        {
            return Json(new { success = false, message = "Товар закончился на складе. Подпишитесь на лист ожидания." });
        }

        var userId = GetCurrentUserId();
        var existingQty = _store.GetCart(userId).Items.FirstOrDefault(i => i.ProductId == id)?.Quantity ?? 0;
        if (existingQty >= product.StockQuantity)
        {
            return Json(new
            {
                success = false,
                message = $"В наличии только {product.StockQuantity} шт. — больше добавить нельзя."
            });
        }

        var cart = await Dispatcher.SendCommandAsync<AddToCartCommand, Cart>(
            new AddToCartCommand(userId, id, Math.Max(1, quantity))
        );

        return Json(new
        {
            success = true,
            message = "Товар успешно добавлен в корзину!",
            count = cart.TotalItemsCount,
            total = cart.TotalAmount
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, int quantity)
    {
        var userId = GetCurrentUserId();
        var cart = await Dispatcher.SendCommandAsync<UpdateCartItemQuantityCommand, Cart>(
            new UpdateCartItemQuantityCommand(userId, id, quantity)
        );

        var item = cart.Items.FirstOrDefault(i => i.ProductId == id);
        var actualQty = item?.Quantity ?? 0;

        var shippingCost = DeliveryMethods.CalculateShipping(cart.TotalAmount, DeliveryMethods.Courier);
        var amountToFreeShipping = Math.Max(0m, DeliveryMethods.FreeShippingThreshold - cart.TotalAmount);

        return Json(new
        {
            success = true,
            itemTotal = item?.TotalPrice ?? 0,
            itemQuantity = actualQty,
            stockLimited = quantity > 0 && actualQty < quantity,
            count = cart.TotalItemsCount,
            total = cart.TotalAmount,
            shippingCost,
            amountToFreeShipping
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var userId = GetCurrentUserId();
        var cart = await Dispatcher.SendCommandAsync<RemoveFromCartCommand, Cart>(
            new RemoveFromCartCommand(userId, id)
        );

        var shippingCost = DeliveryMethods.CalculateShipping(cart.TotalAmount, DeliveryMethods.Courier);
        var amountToFreeShipping = Math.Max(0m, DeliveryMethods.FreeShippingThreshold - cart.TotalAmount);

        return Json(new
        {
            success = true,
            message = "Товар удален из корзины",
            count = cart.TotalItemsCount,
            total = cart.TotalAmount,
            shippingCost,
            amountToFreeShipping
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        var userId = GetCurrentUserId();
        await Dispatcher.SendCommandAsync<ClearCartCommand, Cart>(new ClearCartCommand(userId));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyPromo(string? code)
    {
        var userId = GetCurrentUserId();
        var cart = await Dispatcher.SendQueryAsync<GetCartQuery, CartDto>(new GetCartQuery(userId));

        if (string.IsNullOrWhiteSpace(code))
        {
            return Json(new
            {
                success = false,
                message = "Введите промокод.",
                subtotal = cart.TotalAmount,
                discountAmount = 0m,
                shippingCost = cart.ShippingCost,
                total = cart.TotalAmount + cart.ShippingCost
            });
        }

        var promo = _store.FindPromoCode(code);
        if (promo == null)
        {
            return Json(new
            {
                success = false,
                message = $"Промокод «{code.Trim()}» не найден или недействителен.",
                subtotal = cart.TotalAmount,
                discountAmount = 0m,
                shippingCost = cart.ShippingCost,
                total = cart.TotalAmount + cart.ShippingCost
            });
        }

        if (cart.TotalAmount < promo.MinOrderAmount)
        {
            return Json(new
            {
                success = false,
                message = $"Промокод {promo.Code} действует при заказе от {promo.MinOrderAmount:N0} ₽.",
                subtotal = cart.TotalAmount,
                discountAmount = 0m,
                shippingCost = cart.ShippingCost,
                total = cart.TotalAmount + cart.ShippingCost
            });
        }

        var discountAmount = promo.DiscountPercent > 0
            ? Math.Round(cart.TotalAmount * promo.DiscountPercent / 100m, 0)
            : 0m;
        var shippingCost = DeliveryMethods.CalculateShipping(cart.TotalAmount - discountAmount, DeliveryMethods.Courier, promo.FreeShipping);
        var total = Math.Max(0m, cart.TotalAmount - discountAmount + shippingCost);

        return Json(new
        {
            success = true,
            code = promo.Code,
            description = promo.Description,
            discountPercent = promo.DiscountPercent,
            freeShipping = promo.FreeShipping,
            discountAmount,
            shippingCost,
            subtotal = cart.TotalAmount,
            total,
            message = $"Промокод {promo.Code} применён! {promo.Description}."
        });
    }

    // Данные для выдвижной мини-корзины в шапке
    [HttpGet]
    public async Task<IActionResult> MiniCart()
    {
        var userId = GetCurrentUserId();
        var cart = await Dispatcher.SendQueryAsync<GetCartQuery, CartDto>(new GetCartQuery(userId));
        return Json(new
        {
            count = cart.TotalItemsCount,
            total = cart.TotalAmount,
            shippingCost = cart.ShippingCost,
            freeShippingThreshold = cart.FreeShippingThreshold,
            amountToFreeShipping = cart.AmountToFreeShipping,
            items = cart.Items.Select(i => new
            {
                i.ProductId,
                i.ProductName,
                i.ProductImage,
                i.UnitPrice,
                i.Quantity,
                i.TotalPrice
            })
        });
    }
}

