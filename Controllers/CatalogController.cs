using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using OnlineStore.CQRS;
using OnlineStore.CQRS.Commands;
using OnlineStore.CQRS.Queries;
using OnlineStore.Models.Domain;

namespace OnlineStore.Controllers;

public class CatalogController : BaseController
{
    public CatalogController(IDispatcher dispatcher) : base(dispatcher)
    {
    }

    private static List<string> NormalizeBrands(string? brand, List<string>? brands)
    {
        var result = new List<string>();
        if (brands != null)
        {
            result.AddRange(brands.Where(b => !string.IsNullOrWhiteSpace(b) && b != "Все").Select(b => b.Trim()));
        }
        if (!string.IsNullOrWhiteSpace(brand) && brand != "Все")
        {
            result.Add(brand.Trim());
        }
        return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? category,
        string? type,
        string? search,
        string? sort,
        bool discounts = false,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        bool inStock = false,
        string? brand = null,
        List<string>? brands = null,
        double? minRating = null,
        int? year = null,
        List<string>? tags = null,
        int page = 1)
    {
        var userId = GetCurrentUserId();
        var selectedBrands = NormalizeBrands(brand, brands);
        var selectedTags = (tags ?? new List<string>())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var products = await Dispatcher.SendQueryAsync<GetProductsQuery, List<ProductDto>>(
            new GetProductsQuery(
                Category: category,
                SearchQuery: search,
                SortBy: sort,
                OnlyDiscounts: discounts,
                CurrentUserId: userId,
                MinPrice: minPrice,
                MaxPrice: maxPrice,
                OnlyInStock: inStock,
                ProductType: type,
                Brands: selectedBrands,
                MinRating: minRating,
                ReleaseYear: year,
                Tags: selectedTags)
        );

        var facets = await Dispatcher.SendQueryAsync<GetCatalogFacetsQuery, CatalogFilterMetadataDto>(
            new GetCatalogFacetsQuery(
                Category: category,
                ProductType: type,
                SearchQuery: search,
                OnlyDiscounts: discounts,
                MinPrice: minPrice,
                MaxPrice: maxPrice,
                OnlyInStock: inStock,
                Brands: selectedBrands,
                MinRating: minRating,
                ReleaseYear: year,
                Tags: selectedTags)
        );

        // Фильтруем и отдаем по 12 товаров на страницу, чтобы сетка не растягивалась
        const int pageSize = 12;
        int totalCount = products.Count;
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        int currentPage = Math.Clamp(page, 1, totalPages);
        var pagedProducts = products.Skip((currentPage - 1) * pageSize).Take(pageSize).ToList();

        ViewBag.Categories = facets.Categories;
        ViewBag.Facets = facets;
        ViewBag.Brands = facets.Brands.Select(b => b.Value).ToArray();
        ViewBag.SelectedCategory = category ?? "Все";
        ViewBag.SelectedType = type ?? "Все";
        ViewBag.SelectedBrand = selectedBrands.Count == 1 ? selectedBrands[0] : "Все";
        ViewBag.SelectedBrands = selectedBrands;
        ViewBag.SelectedTags = selectedTags;
        ViewBag.SelectedMinRating = minRating;
        ViewBag.SelectedYear = year;
        ViewBag.SearchQuery = search;
        ViewBag.SortBy = sort ?? "default";
        ViewBag.OnlyDiscounts = discounts;
        ViewBag.MinPrice = minPrice;
        ViewBag.MaxPrice = maxPrice;
        ViewBag.OnlyInStock = inStock;
        ViewBag.TotalFilteredCount = totalCount;
        ViewBag.CurrentPage = currentPage;
        ViewBag.TotalPages = totalPages;

        return View(pagedProducts);
    }

    [HttpGet]
    public async Task<IActionResult> FilterCount(
        string? category,
        string? type,
        string? search,
        bool discounts = false,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        bool inStock = false,
        string? brand = null,
        List<string>? brands = null,
        double? minRating = null,
        int? year = null,
        List<string>? tags = null)
    {
        var selectedBrands = NormalizeBrands(brand, brands);
        var selectedTags = (tags ?? new List<string>())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var products = await Dispatcher.SendQueryAsync<GetProductsQuery, List<ProductDto>>(
            new GetProductsQuery(
                Category: category,
                SearchQuery: search,
                OnlyDiscounts: discounts,
                MinPrice: minPrice,
                MaxPrice: maxPrice,
                OnlyInStock: inStock,
                ProductType: type,
                Brands: selectedBrands,
                MinRating: minRating,
                ReleaseYear: year,
                Tags: selectedTags)
        );

        return Json(new { count = products.Count });
    }

    [HttpGet]
    public async Task<IActionResult> FilterFacets(
        string? category,
        string? type,
        string? search,
        bool discounts = false,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        bool inStock = false,
        string? brand = null,
        List<string>? brands = null,
        double? minRating = null,
        int? year = null,
        List<string>? tags = null)
    {
        var selectedBrands = NormalizeBrands(brand, brands);
        var selectedTags = (tags ?? new List<string>())
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var facets = await Dispatcher.SendQueryAsync<GetCatalogFacetsQuery, CatalogFilterMetadataDto>(
            new GetCatalogFacetsQuery(
                Category: category,
                ProductType: type,
                SearchQuery: search,
                OnlyDiscounts: discounts,
                MinPrice: minPrice,
                MaxPrice: maxPrice,
                OnlyInStock: inStock,
                Brands: selectedBrands,
                MinRating: minRating,
                ReleaseYear: year,
                Tags: selectedTags)
        );

        return Json(new
        {
            count = facets.FilteredCount,
            discountsCount = facets.DiscountsCount,
            inStockCount = facets.InStockCount,
            productTypes = facets.ProductTypes.Select(x => new { value = x.Value, count = x.Count }),
            brands = facets.Brands.Select(x => new { value = x.Value, count = x.Count }),
            years = facets.Years.Select(x => new { value = x.Value, count = x.Count }),
            tags = facets.Tags.Select(x => new { value = x.Value, count = x.Count })
        });
    }

    [HttpGet]
    public async Task<IActionResult> QuickSearch(string? q)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
        {
            return Json(Array.Empty<object>());
        }

        var userId = GetCurrentUserId();
        var products = await Dispatcher.SendQueryAsync<GetProductsQuery, List<ProductDto>>(
            new GetProductsQuery(SearchQuery: q.Trim(), CurrentUserId: userId)
        );

        var items = products.Take(5).Select(p => new
        {
            id = p.Id,
            name = p.Name,
            category = p.Category,
            imageUrl = p.ImageUrl,
            price = p.Price,
            effectivePrice = p.EffectivePrice,
            hasLowStockDiscount = p.HasLowStockDiscount,
            isOutOfStock = p.IsOutOfStock
        });

        return Json(items);
    }

    [HttpGet]
    public async Task<IActionResult> GetByIds(string? ids)
    {
        if (string.IsNullOrWhiteSpace(ids)) return Json(Array.Empty<object>());

        var parsedIds = ids.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => int.TryParse(s.Trim(), out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .Take(8)
            .ToList();

        if (parsedIds.Count == 0) return Json(Array.Empty<object>());

        var userId = GetCurrentUserId();
        var allProducts = await Dispatcher.SendQueryAsync<GetProductsQuery, List<ProductDto>>(
            new GetProductsQuery(CurrentUserId: userId)
        );

        var byId = allProducts.ToDictionary(p => p.Id);
        var ordered = parsedIds
            .Where(id => byId.ContainsKey(id))
            .Select(id => byId[id])
            .Select(p => new
            {
                id = p.Id,
                name = p.Name,
                category = p.Category,
                imageUrl = p.ImageUrl,
                price = p.Price,
                effectivePrice = p.EffectivePrice,
                hasLowStockDiscount = p.HasLowStockDiscount,
                isOutOfStock = p.IsOutOfStock,
                averageRating = p.AverageRating
            });

        return Json(ordered);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = GetCurrentUserId();
        var details = await Dispatcher.SendQueryAsync<GetProductByIdQuery, ProductDetailsDto?>(
            new GetProductByIdQuery(id, userId)
        );

        if (details == null)
        {
            return NotFound("Товар не найден");
        }

        return View(details);
    }

    // Лайк / избранное через AJAX (клиент дергает через fetch, ответ JSON)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFavorite(int id)
    {
        var userId = GetCurrentUserId();
        var isFavorite = await Dispatcher.SendCommandAsync<ToggleFavoriteCommand, bool>(
            new ToggleFavoriteCommand(userId, id)
        );

        var allFavs = await Dispatcher.SendQueryAsync<GetFavoritesQuery, List<ProductDto>>(
            new GetFavoritesQuery(userId)
        );

        return Json(new { success = true, isFavorite, count = allFavs.Count });
    }

    [HttpGet]
    public async Task<IActionResult> Favorites()
    {
        var userId = GetCurrentUserId();
        var favs = await Dispatcher.SendQueryAsync<GetFavoritesQuery, List<ProductDto>>(
            new GetFavoritesQuery(userId)
        );

        return View(favs);
    }

    // Переключаем товар в списке сравнения (считаем и общий счетчик, и счетчик внутри типа устройства)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleComparison(int id)
    {
        var userId = GetCurrentUserId();
        var inComparison = await Dispatcher.SendCommandAsync<ToggleComparisonCommand, bool>(
            new ToggleComparisonCommand(userId, id)
        );

        var details = await Dispatcher.SendQueryAsync<GetProductByIdQuery, ProductDetailsDto?>(
            new GetProductByIdQuery(id, userId)
        );
        var productType = details?.Product.ProductType ?? string.Empty;

        var comparisonPage = await Dispatcher.SendQueryAsync<GetComparisonGroupsQuery, ComparisonPageDto>(
            new GetComparisonGroupsQuery(userId, productType)
        );
        var groupCount = comparisonPage.Groups
            .FirstOrDefault(g => g.ProductType.Equals(productType, StringComparison.OrdinalIgnoreCase))
            ?.Products.Count ?? 0;

        return Json(new
        {
            success = true,
            inComparison,
            count = comparisonPage.TotalCount,
            productType,
            groupCount,
            groupsCount = comparisonPage.Groups.Count
        });
    }

    [HttpGet]
    public async Task<IActionResult> Compare(string? type = null)
    {
        var userId = GetCurrentUserId();
        var comparisonPage = await Dispatcher.SendQueryAsync<GetComparisonGroupsQuery, ComparisonPageDto>(
            new GetComparisonGroupsQuery(userId, type)
        );

        return View(comparisonPage);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearComparison(string? type = null)
    {
        var userId = GetCurrentUserId();
        await Dispatcher.SendCommandAsync<ClearComparisonCommand, bool>(new ClearComparisonCommand(userId, type));
        return RedirectToAction(nameof(Compare));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToWaitlist(int id, string? email)
    {
        var userId = GetCurrentUserId();
        var claimEmail = User.FindFirst(ClaimTypes.Email)?.Value;
        var userEmail = !string.IsNullOrWhiteSpace(email)
            ? email.Trim()
            : (!string.IsNullOrWhiteSpace(claimEmail) ? claimEmail : "guest@store.local");

        if (!string.IsNullOrWhiteSpace(email) && !System.Net.Mail.MailAddress.TryCreate(userEmail, out _))
        {
            return Json(new { success = false, message = "Введите корректный адрес электронной почты." });
        }

        var added = await Dispatcher.SendCommandAsync<AddToWaitlistCommand, bool>(
            new AddToWaitlistCommand(userId, userEmail, id)
        );

        return Json(new
        {
            success = true,
            added,
            message = added ? $"Товар добавлен в лист ожидания ({userEmail}). Мы уведомим вас при поступлении!" : "Товар уже находится в вашем листе ожидания."
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveFromWaitlist(int id)
    {
        var userId = GetCurrentUserId();
        await Dispatcher.SendCommandAsync<RemoveFromWaitlistCommand, bool>(
            new RemoveFromWaitlistCommand(userId, id)
        );
        TempData["SuccessMessage"] = "Товар удалён из листа ожидания.";
        return RedirectToAction("Profile", "Account");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int productId, int rating, string comment)
    {
        // Отзывы могут оставлять только залогиненные пользователи
        if (User.Identity?.IsAuthenticated != true)
        {
            TempData["ErrorMessage"] = "Для публикации отзыва необходимо войти в личный кабинет.";
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Details", new { id = productId }) });
        }

        if (string.IsNullOrWhiteSpace(comment) || comment.Trim().Length > 2000)
        {
            TempData["ErrorMessage"] = "Текст отзыва должен содержать от 1 до 2000 символов.";
            return RedirectToAction(nameof(Details), new { id = productId });
        }

        var userId = GetCurrentUserId();
        var userName = GetCurrentUserName();
        int safeRating = Math.Clamp(rating, 1, 5);

        await Dispatcher.SendCommandAsync<AddReviewCommand, Review>(
            new AddReviewCommand(productId, userId, userName, safeRating, comment.Trim())
        );

        TempData["SuccessMessage"] = "Спасибо за ваш отзыв! Он успешно опубликован.";
        return RedirectToAction(nameof(Details), new { id = productId });
    }
}

