using System.Text;
using Microsoft.AspNetCore.Authorization;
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

// Общая панель для админа и модератора; создание/удаление товаров и управление ролями закрыты отдельно только для Admin
[Authorize(Roles = $"{UserRoles.Admin},{UserRoles.Moderator}")]
public class AdminController : BaseController
{
    private readonly IStoreDataService _store;
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly IWebHostEnvironment _env;

    public AdminController(
        IDispatcher dispatcher,
        IStoreDataService store,
        IHubContext<ChatHub> hubContext,
        IWebHostEnvironment env) : base(dispatcher)
    {
        _store = store;
        _hubContext = hubContext;
        _env = env;
    }

    private void PopulateAdminNavBadges()
    {
        var orders = _store.GetAllOrders();
        var products = _store.GetAllProducts();
        var reviews = _store.GetAllReviews();
        var supportMessages = _store.GetChatMessages(supportOnly: true);

        ViewBag.NavPendingOrders = orders.Count(o => o.Status == OrderStatus.New || o.Status == OrderStatus.Processing);
        ViewBag.NavLowStock = products.Count(p => p.StockQuantity < 3);
        ViewBag.NavUnansweredReviews = reviews.Count(r => string.IsNullOrEmpty(r.ModeratorReply));
        ViewBag.NavOpenTickets = supportMessages.Count(m => m.IsSupportTicket && !m.IsResolved);
        ViewBag.NavUsersCount = _store.GetAllUsers().Count;
    }

    private static Dictionary<string, string> ParseSpecifications(string? specsText)
    {
        var dict = new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(specsText)) return dict;

        var lines = specsText.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var idx = line.IndexOf(':');
            if (idx > 0 && idx < line.Length - 1)
            {
                var key = line[..idx].Trim();
                var val = line[(idx + 1)..].Trim();
                if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val))
                {
                    dict[key] = val;
                }
            }
        }
        return dict;
    }

    private static List<string> ParseTags(string? tagsText)
    {
        if (string.IsNullOrWhiteSpace(tagsText)) return new List<string>();
        return tagsText
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim())
            .Where(t => !string.IsNullOrEmpty(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var orders = await Dispatcher.SendQueryAsync<GetAllOrdersQuery, List<OrderDto>>(new GetAllOrdersQuery());
        var products = await Dispatcher.SendQueryAsync<GetProductsQuery, List<ProductDto>>(new GetProductsQuery());
        var users = await Dispatcher.SendQueryAsync<GetAllUsersQuery, List<UserDto>>(new GetAllUsersQuery());
        var reviews = await Dispatcher.SendQueryAsync<GetAllReviewsQuery, List<ReviewAdminDto>>(new GetAllReviewsQuery());
        var supportMessages = await Dispatcher.SendQueryAsync<GetChatMessagesQuery, List<ChatMessageDto>>(new GetChatMessagesQuery(SupportOnly: true));

        PopulateAdminNavBadges();

        var validOrders = orders.Where(o => o.Status != OrderStatus.Cancelled).ToList();
        var today = DateTime.Now.Date;
        var dailyLabels = new List<string>();
        var dailyRevenue = new List<decimal>();
        var dailyCounts = new List<int>();

        for (int i = 9; i >= 0; i--)
        {
            var day = today.AddDays(-i);
            var dayOrders = validOrders.Where(o => o.CreatedAt.ToLocalTime().Date == day).ToList();
            dailyLabels.Add(day.ToString("dd.MM"));
            dailyRevenue.Add(dayOrders.Sum(o => o.TotalAmount));
            dailyCounts.Add(dayOrders.Count);
        }

        var prodCategoryMap = products.ToDictionary(p => p.Id, p => p.Category);
        var categoryStats = validOrders
            .SelectMany(o => o.Items)
            .GroupBy(item => prodCategoryMap.TryGetValue(item.ProductId, out var cat) ? cat : "Прочее")
            .Select(g => new { Category = g.Key, Revenue = g.Sum(x => x.TotalPrice) })
            .OrderByDescending(x => x.Revenue)
            .ToList();

        ViewBag.ChartDailyLabels = dailyLabels;
        ViewBag.ChartDailyRevenue = dailyRevenue;
        ViewBag.ChartDailyCounts = dailyCounts;
        ViewBag.ChartCategoryLabels = categoryStats.Select(x => x.Category).ToList();
        ViewBag.ChartCategoryRevenue = categoryStats.Select(x => x.Revenue).ToList();

        var model = new AdminDashboardViewModel
        {
            Orders = orders,
            Products = products,
            Users = users,
            Reviews = reviews,
            SupportMessages = supportMessages
        };

        return View(model);
    }

    private static IEnumerable<OrderDto> FilterOrders(IEnumerable<OrderDto> allOrders, string? status, string? search)
    {
        var filtered = allOrders;
        if (!string.IsNullOrWhiteSpace(status) && status != "Все")
        {
            filtered = filtered.Where(o => o.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            filtered = filtered.Where(o =>
                o.OrderNumber.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                o.CustomerName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                o.CustomerPhone.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                o.ShippingAddress.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        return filtered;
    }

    [HttpGet]
    public async Task<IActionResult> Orders(string? status, string? search)
    {
        var allOrders = await Dispatcher.SendQueryAsync<GetAllOrdersQuery, List<OrderDto>>(new GetAllOrdersQuery());
        PopulateAdminNavBadges();

        var statusCounts = OrderStatus.All.ToDictionary(s => s, s => allOrders.Count(o => o.Status == s));
        ViewBag.TotalOrdersCount = allOrders.Count;
        ViewBag.StatusCounts = statusCounts;

        var filtered = FilterOrders(allOrders, status, search).ToList();

        ViewBag.CurrentStatus = status ?? "Все";
        ViewBag.Search = search ?? string.Empty;
        ViewBag.AllStatuses = OrderStatus.All;
        return View(filtered);
    }

    [HttpGet]
    public async Task<IActionResult> ExportOrdersCsv(string? status, string? search)
    {
        var allOrders = await Dispatcher.SendQueryAsync<GetAllOrdersQuery, List<OrderDto>>(new GetAllOrdersQuery());
        var filtered = FilterOrders(allOrders, status, search).ToList();

        static string CsvEscape(string? value)
        {
            var s = (value ?? string.Empty).Replace("\"", "\"\"");
            return $"\"{s}\"";
        }

        var sb = new StringBuilder();
        sb.AppendLine("Номер заказа;Дата;Клиент;Телефон;Доставка;Адрес;Оплата;Промокод;Скидка;Стоимость доставки;Итого;Статус;Состав");

        foreach (var o in filtered)
        {
            var itemsSummary = string.Join(" | ", o.Items.Select(i => $"{i.ProductName} x{i.Quantity}"));
            sb.AppendLine(string.Join(";",
                CsvEscape(o.OrderNumber),
                CsvEscape(o.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm")),
                CsvEscape(o.CustomerName),
                CsvEscape(o.CustomerPhone),
                CsvEscape(o.DeliveryMethod),
                CsvEscape(o.ShippingAddress),
                CsvEscape(o.PaymentMethod),
                CsvEscape(o.PromoCode ?? "—"),
                o.DiscountAmount.ToString("0"),
                o.ShippingCost.ToString("0"),
                o.TotalAmount.ToString("0"),
                CsvEscape(o.Status),
                CsvEscape(itemsSummary)));
        }

        // Добавляем UTF-8 BOM, чтобы Excel на винде нормально открывал кириллицу
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var fileName = $"electrocore-orders-{DateTime.Now:yyyyMMdd-HHmm}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(string id, string status, string? returnStatus = null, string? returnSearch = null)
    {
        var order = _store.GetOrderById(id);
        if (order == null)
        {
            TempData["ErrorMessage"] = "Заказ не найден.";
            return RedirectToAction(nameof(Orders), new { status = returnStatus, search = returnSearch });
        }

        if (!OrderStatus.All.Contains(status))
        {
            TempData["ErrorMessage"] = "Недопустимый статус заказа.";
            return RedirectToAction(nameof(Orders), new { status = returnStatus, search = returnSearch });
        }

        await Dispatcher.SendCommandAsync<UpdateOrderStatusCommand, bool>(
            new UpdateOrderStatusCommand(id, status)
        );

        await _hubContext.Clients.Groups($"user_{order.UserId}", "Staff").SendAsync("OrderStatusUpdated", new
        {
            orderId = order.Id,
            orderNumber = order.OrderNumber,
            newStatus = status,
            userId = order.UserId
        });

        TempData["SuccessMessage"] = $"Статус заказа {order.OrderNumber} изменён на '{status}'.";
        return RedirectToAction(nameof(Orders), new { status = returnStatus, search = returnSearch });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditOrder(AdminOrderEditViewModel model, string? returnStatus = null, string? returnSearch = null)
    {
        var existingOrder = await Dispatcher.SendQueryAsync<GetOrderByIdQuery, OrderDto?>(new GetOrderByIdQuery(model.Id));
        if (existingOrder == null)
        {
            TempData["ErrorMessage"] = "Заказ не найден.";
            return RedirectToAction(nameof(Orders), new { status = returnStatus, search = returnSearch });
        }

        if (model.DeliveryMethod == DeliveryMethods.Pickup && string.IsNullOrWhiteSpace(model.ShippingAddress))
        {
            model.ShippingAddress = "Пункт выдачи ELECTROCORE (Москва, Пресненская наб., 12)";
            ModelState.Remove(nameof(model.ShippingAddress));
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Проверьте корректность заполнения данных заказа.";
            return RedirectToAction(nameof(Orders), new { status = returnStatus, search = returnSearch });
        }

        var oldStatus = existingOrder.Status;
        var res = await Dispatcher.SendCommandAsync<EditOrderCommand, OrderActionResult>(
            new EditOrderCommand(
                model.Id,
                model.CustomerName,
                model.CustomerPhone,
                model.ShippingAddress,
                model.DeliveryMethod,
                model.PaymentMethod,
                model.Comment,
                model.Status
            )
        );

        if (!res.Success)
        {
            TempData["ErrorMessage"] = res.Error ?? "Не удалось обновить заказ.";
            return RedirectToAction(nameof(Orders), new { status = returnStatus, search = returnSearch });
        }

        if (oldStatus != model.Status)
        {
            await _hubContext.Clients.Groups($"user_{existingOrder.UserId}", "Staff").SendAsync("OrderStatusUpdated", new
            {
                orderId = existingOrder.Id,
                orderNumber = existingOrder.OrderNumber,
                newStatus = model.Status,
                userId = existingOrder.UserId
            });
        }

        TempData["SuccessMessage"] = $"Заказ {existingOrder.OrderNumber} успешно обновлён.";
        return RedirectToAction(nameof(Orders), new { status = returnStatus, search = returnSearch });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteOrder(string id, string? returnStatus = null, string? returnSearch = null)
    {
        var success = await Dispatcher.SendCommandAsync<DeleteOrderCommand, bool>(new DeleteOrderCommand(id));
        if (success)
        {
            TempData["SuccessMessage"] = "Заказ успешно удалён.";
        }
        else
        {
            TempData["ErrorMessage"] = "Не удалось удалить заказ.";
        }
        return RedirectToAction(nameof(Orders), new { status = returnStatus, search = returnSearch });
    }

    [HttpGet]
    public async Task<IActionResult> Products(string? search = null, string? category = null, string? stockFilter = "all")
    {
        PopulateAdminNavBadges();
        var allProducts = await Dispatcher.SendQueryAsync<GetProductsQuery, List<ProductDto>>(new GetProductsQuery());
        var categories = allProducts.Select(p => p.Category).Distinct().OrderBy(c => c).ToList();

        var filtered = allProducts.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            filtered = filtered.Where(p =>
                p.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                p.ShortDescription.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                p.Id.ToString() == q);
        }

        if (!string.IsNullOrWhiteSpace(category) && category != "Все")
        {
            filtered = filtered.Where(p => p.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        }

        filtered = stockFilter switch
        {
            "low_stock" => filtered.Where(p => p.HasLowStockDiscount),
            "out_of_stock" => filtered.Where(p => p.IsOutOfStock),
            "in_stock" => filtered.Where(p => p.StockQuantity >= 3),
            _ => filtered
        };

        var imagesDir = Path.Combine(_env.WebRootPath, "images", "products");
        var availableImages = Directory.Exists(imagesDir)
            ? Directory.GetFiles(imagesDir)
                .Select(f => "/images/products/" + Path.GetFileName(f))
                .OrderBy(x => x)
                .ToList()
            : new List<string>();

        ViewBag.Categories = categories;
        ViewBag.Search = search ?? string.Empty;
        ViewBag.SelectedCategory = category ?? "Все";
        ViewBag.StockFilter = stockFilter ?? "all";
        ViewBag.AvailableImages = availableImages;
        ViewBag.TotalProductsCount = allProducts.Count;
        ViewBag.LowStockCount = allProducts.Count(p => p.HasLowStockDiscount);
        ViewBag.OutOfStockCount = allProducts.Count(p => p.IsOutOfStock);

        return View(filtered.ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStock(int id, int stock, string? search = null, string? category = null, string? stockFilter = null)
    {
        var notifiedUsers = await Dispatcher.SendCommandAsync<UpdateProductStockWithNotificationsCommand, List<string>>(
            new UpdateProductStockWithNotificationsCommand(id, stock)
        );
        var details = await Dispatcher.SendQueryAsync<GetProductByIdQuery, ProductDetailsDto?>(new GetProductByIdQuery(id));
        var p = details?.Product;

        // Если обновили остаток с 0 до >0, рассылаем пуш всем, кто ждал товар в листе ожидания
        if (p != null && notifiedUsers.Count > 0)
        {
            foreach (var uid in notifiedUsers)
            {
                await _hubContext.Clients.Group($"user_{uid}").SendAsync("WaitlistRestocked", new
                {
                    productId = p.Id,
                    productName = p.Name,
                    stock = p.StockQuantity
                });
            }
        }

        var discountMsg = p != null && p.HasLowStockDiscount
            ? " (Включилась автоматическая скидка 30% из-за низкого остатка < 3 шт.!)"
            : "";

        TempData["SuccessMessage"] = $"Остаток товара обновлён: {Math.Max(0, stock)} шт.{discountMsg}";
        return RedirectToAction(nameof(Products), new { search, category, stockFilter });
    }

    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(AdminProductEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Проверьте корректность заполнения карточки товара.";
            return RedirectToAction(nameof(Products));
        }

        var product = new Product
        {
            Name = model.Name.Trim(),
            Category = model.Category.Trim(),
            Brand = model.Brand?.Trim() ?? string.Empty,
            ProductType = model.ProductType?.Trim() ?? string.Empty,
            ReleaseYear = model.ReleaseYear > 0 ? model.ReleaseYear : 2025,
            WarrantyMonths = model.WarrantyMonths >= 0 ? model.WarrantyMonths : 12,
            Tags = ParseTags(model.TagsText),
            ShortDescription = model.ShortDescription.Trim(),
            FullDescription = string.IsNullOrWhiteSpace(model.FullDescription) ? model.ShortDescription.Trim() : model.FullDescription.Trim(),
            Price = model.Price,
            StockQuantity = model.StockQuantity,
            ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? "/images/products/iphone-16-pro-natural.jpg" : model.ImageUrl.Trim(),
            IsFeatured = model.IsFeatured,
            Specifications = ParseSpecifications(model.SpecificationsText)
        };

        var created = await Dispatcher.SendCommandAsync<CreateProductCommand, Product>(new CreateProductCommand(product));
        TempData["SuccessMessage"] = $"Товар '{created.Name}' (ID #{created.Id}) добавлен в каталог.";
        return RedirectToAction(nameof(Products));
    }

    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(AdminProductEditViewModel model)
    {
        var existing = _store.GetProductById(model.Id);
        if (existing == null)
        {
            TempData["ErrorMessage"] = "Товар не найден.";
            return RedirectToAction(nameof(Products));
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Проверьте корректность данных товара.";
            return RedirectToAction(nameof(Products));
        }

        var specs = string.IsNullOrWhiteSpace(model.SpecificationsText)
            ? existing.Specifications
            : ParseSpecifications(model.SpecificationsText);

        var updated = new Product
        {
            Id = existing.Id,
            Name = model.Name.Trim(),
            Category = model.Category.Trim(),
            Brand = string.IsNullOrWhiteSpace(model.Brand) ? existing.Brand : model.Brand.Trim(),
            ProductType = string.IsNullOrWhiteSpace(model.ProductType) ? existing.ProductType : model.ProductType.Trim(),
            ReleaseYear = model.ReleaseYear > 0 ? model.ReleaseYear : existing.ReleaseYear,
            WarrantyMonths = model.WarrantyMonths >= 0 ? model.WarrantyMonths : existing.WarrantyMonths,
            Tags = model.TagsText != null ? ParseTags(model.TagsText) : existing.Tags,
            ShortDescription = model.ShortDescription.Trim(),
            FullDescription = string.IsNullOrWhiteSpace(model.FullDescription) ? existing.FullDescription : model.FullDescription.Trim(),
            Price = model.Price,
            StockQuantity = model.StockQuantity,
            ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? existing.ImageUrl : model.ImageUrl.Trim(),
            IsFeatured = model.IsFeatured,
            Specifications = specs
        };

        await Dispatcher.SendCommandAsync<UpdateProductCommand, bool>(new UpdateProductCommand(updated));
        TempData["SuccessMessage"] = $"Карточка товара '{updated.Name}' обновлена.";
        return RedirectToAction(nameof(Products));
    }

    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var deleted = await Dispatcher.SendCommandAsync<DeleteProductCommand, bool>(new DeleteProductCommand(id));
        if (deleted)
        {
            TempData["SuccessMessage"] = "Товар удалён из каталога.";
        }
        else
        {
            TempData["ErrorMessage"] = "Не удалось удалить товар.";
        }
        return RedirectToAction(nameof(Products));
    }

    [HttpGet]
    public async Task<IActionResult> Reviews(string? filter = "all", string? search = null)
    {
        PopulateAdminNavBadges();

        var allReviews = await Dispatcher.SendQueryAsync<GetAllReviewsQuery, List<ReviewAdminDto>>(new GetAllReviewsQuery("all"));
        ViewBag.TotalReviewsCount = allReviews.Count;
        ViewBag.UnansweredCount = allReviews.Count(r => string.IsNullOrEmpty(r.ModeratorReply));
        ViewBag.AnsweredCount = allReviews.Count(r => !string.IsNullOrEmpty(r.ModeratorReply));
        ViewBag.LowRatingCount = allReviews.Count(r => r.Rating <= 3);

        var reviews = await Dispatcher.SendQueryAsync<GetAllReviewsQuery, List<ReviewAdminDto>>(new GetAllReviewsQuery(filter));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            reviews = reviews.Where(r =>
                r.ProductName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                r.UserName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                r.Comment.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (r.ModeratorReply != null && r.ModeratorReply.Contains(q, StringComparison.OrdinalIgnoreCase))
            ).ToList();
        }

        ViewBag.Filter = filter ?? "all";
        ViewBag.Search = search ?? string.Empty;
        return View(reviews);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReplyReview(string reviewId, int productId, string reply, string? returnTo = null)
    {
        if (string.IsNullOrWhiteSpace(reply))
        {
            TempData["ErrorMessage"] = "Текст ответа не может быть пустым.";
            return returnTo == "admin"
                ? RedirectToAction(nameof(Reviews))
                : RedirectToAction("Details", "Catalog", new { id = productId });
        }

        var modName = GetCurrentUserName();
        await Dispatcher.SendCommandAsync<ReplyReviewCommand, bool>(
            new ReplyReviewCommand(reviewId, modName, reply.Trim())
        );

        TempData["SuccessMessage"] = "Официальный ответ модератора сохранён!";
        return returnTo == "admin"
            ? RedirectToAction(nameof(Reviews))
            : RedirectToAction("Details", "Catalog", new { id = productId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(string reviewId, int? productId = null, string? returnTo = null)
    {
        var deleted = await Dispatcher.SendCommandAsync<DeleteReviewCommand, bool>(new DeleteReviewCommand(reviewId));
        if (deleted)
        {
            TempData["SuccessMessage"] = "Отзыв удалён модератором.";
        }
        else
        {
            TempData["ErrorMessage"] = "Отзыв не найден.";
        }

        if (returnTo == "details" && productId.HasValue)
        {
            return RedirectToAction("Details", "Catalog", new { id = productId.Value });
        }
        return RedirectToAction(nameof(Reviews));
    }

    // Модератор и админ могут просматривать пользователей, а менять/удалять роли может только Admin
    [HttpGet]
    public async Task<IActionResult> Users(string? search = null, string? role = null)
    {
        PopulateAdminNavBadges();

        var allUsers = await Dispatcher.SendQueryAsync<GetAllUsersQuery, List<UserDto>>(new GetAllUsersQuery());
        var allOrders = await Dispatcher.SendQueryAsync<GetAllOrdersQuery, List<OrderDto>>(new GetAllOrdersQuery());
        var allRoles = await Dispatcher.SendQueryAsync<GetAllRolesQuery, List<string>>(new GetAllRolesQuery());

        var orderCounts = allOrders
            .GroupBy(o => o.UserId)
            .ToDictionary(g => g.Key, g => g.Count());
        var orderTotals = allOrders
            .Where(o => o.Status != OrderStatus.Cancelled)
            .GroupBy(o => o.UserId)
            .ToDictionary(g => g.Key, g => g.Sum(o => o.TotalAmount));

        var filtered = allUsers.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(role) && role != "Все")
        {
            filtered = filtered.Where(u =>
                u.Role.Equals(role, StringComparison.OrdinalIgnoreCase) ||
                u.Roles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            filtered = filtered.Where(u =>
                u.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                u.Phone.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        ViewBag.Roles = allRoles.ToArray();
        ViewBag.SystemRoles = UserRoles.All;
        ViewBag.RoleCounts = allRoles.ToDictionary(
            r => r,
            r => allUsers.Count(u => u.Roles.Any(ur => ur.Equals(r, StringComparison.OrdinalIgnoreCase)) || u.Role.Equals(r, StringComparison.OrdinalIgnoreCase)));
        ViewBag.TotalUsersCount = allUsers.Count;
        ViewBag.SelectedRole = role ?? "Все";
        ViewBag.Search = search ?? string.Empty;
        ViewBag.OrderCounts = orderCounts;
        ViewBag.OrderTotals = orderTotals;
        ViewBag.CurrentAdminId = GetCurrentUserId();

        return View(filtered.ToList());
    }

    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRole(string roleName)
    {
        var (success, error) = await Dispatcher.SendCommandAsync<CreateRoleCommand, (bool, string?)>(
            new CreateRoleCommand(roleName)
        );
        if (success)
            TempData["SuccessMessage"] = $"Роль «{roleName.Trim()}» добавлена.";
        else
            TempData["ErrorMessage"] = error ?? "Не удалось создать роль.";

        return RedirectToAction(nameof(Users));
    }

    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRole(string roleName)
    {
        var (success, error) = await Dispatcher.SendCommandAsync<DeleteRoleCommand, (bool, string?)>(
            new DeleteRoleCommand(roleName)
        );
        if (success)
            TempData["SuccessMessage"] = $"Роль «{roleName}» удалена.";
        else
            TempData["ErrorMessage"] = error ?? "Не удалось удалить роль.";

        return RedirectToAction(nameof(Users));
    }

    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddUserRole(string userId, string roleName)
    {
        var (success, error) = await Dispatcher.SendCommandAsync<AddUserRoleCommand, (bool, string?)>(
            new AddUserRoleCommand(userId, roleName)
        );
        if (success)
            TempData["SuccessMessage"] = $"Пользователю добавлена роль «{roleName}».";
        else
            TempData["ErrorMessage"] = error ?? "Не удалось добавить роль.";

        return RedirectToAction(nameof(Users));
    }

    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveUserRole(string userId, string roleName)
    {
        // Страховка: не даем админу случайно разжаловать или удалить самого себя или последнего админа в системе
        var currentAdminId = GetCurrentUserId();
        if (userId == currentAdminId && roleName.Equals(UserRoles.Admin, StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = "Вы не можете снять роль администратора с самого себя!";
            return RedirectToAction(nameof(Users));
        }

        var (success, error) = await Dispatcher.SendCommandAsync<RemoveUserRoleCommand, (bool, string?)>(
            new RemoveUserRoleCommand(userId, roleName)
        );
        if (success)
            TempData["SuccessMessage"] = $"Роль «{roleName}» снята с пользователя.";
        else
            TempData["ErrorMessage"] = error ?? "Не удалось снять роль.";

        return RedirectToAction(nameof(Users));
    }

    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRole(string userId, string role)
    {
        var allRoles = await Dispatcher.SendQueryAsync<GetAllRolesQuery, List<string>>(new GetAllRolesQuery());
        if (!allRoles.Any(r => r.Equals(role, StringComparison.OrdinalIgnoreCase)))
        {
            TempData["ErrorMessage"] = "Выбрана недопустимая роль.";
            return RedirectToAction(nameof(Users));
        }

        // Страховка: не даем админу случайно разжаловать или удалить самого себя или последнего админа в системе
        var currentAdminId = GetCurrentUserId();
        if (userId == currentAdminId && role != UserRoles.Admin)
        {
            TempData["ErrorMessage"] = "Вы не можете лишить прав администратора самого себя!";
            return RedirectToAction(nameof(Users));
        }

        var targetUser = _store.GetUserById(userId);
        if (targetUser?.Role == UserRoles.Admin && role != UserRoles.Admin)
        {
            var adminCount = _store.GetAllUsers().Count(u => u.Role == UserRoles.Admin);
            if (adminCount <= 1)
            {
                TempData["ErrorMessage"] = "Невозможно изменить роль: в магазине должен оставаться хотя бы один Администратор!";
                return RedirectToAction(nameof(Users));
            }
        }

        await Dispatcher.SendCommandAsync<UpdateUserRoleCommand, bool>(
            new UpdateUserRoleCommand(userId, role)
        );

        TempData["SuccessMessage"] = "Роль пользователя успешно обновлена.";
        return RedirectToAction(nameof(Users));
    }

    [Authorize(Roles = UserRoles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        // Страховка: не даем админу случайно разжаловать или удалить самого себя или последнего админа в системе
        var currentAdminId = GetCurrentUserId();
        if (userId == currentAdminId)
        {
            TempData["ErrorMessage"] = "Вы не можете удалить свою учётную запись!";
            return RedirectToAction(nameof(Users));
        }

        var targetUser = _store.GetUserById(userId);
        if (targetUser?.Role == UserRoles.Admin)
        {
            var adminCount = _store.GetAllUsers().Count(u => u.Role == UserRoles.Admin);
            if (adminCount <= 1)
            {
                TempData["ErrorMessage"] = "Нельзя удалить единственного администратора магазина.";
                return RedirectToAction(nameof(Users));
            }
        }

        var deleted = await Dispatcher.SendCommandAsync<DeleteUserCommand, bool>(new DeleteUserCommand(userId));
        if (deleted)
        {
            TempData["SuccessMessage"] = $"Пользователь {targetUser?.FullName} удалён.";
        }
        else
        {
            TempData["ErrorMessage"] = "Пользователь не найден.";
        }

        return RedirectToAction(nameof(Users));
    }
}
