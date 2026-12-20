using OnlineStore.CQRS.Queries;
using OnlineStore.Models.Domain;
using OnlineStore.Services.Storage;

namespace OnlineStore.CQRS.Handlers;

public class ProductQueryHandlers :
    IQueryHandler<GetProductsQuery, List<ProductDto>>,
    IQueryHandler<GetCatalogFacetsQuery, CatalogFilterMetadataDto>,
    IQueryHandler<GetProductByIdQuery, ProductDetailsDto?>,
    IQueryHandler<GetCategoriesQuery, List<string>>,
    IQueryHandler<GetFavoritesQuery, List<ProductDto>>,
    IQueryHandler<GetComparisonQuery, List<ProductDto>>,
    IQueryHandler<GetComparisonGroupsQuery, ComparisonPageDto>,
    IQueryHandler<GetWaitlistQuery, List<ProductDto>>
{
    private readonly IStoreDataService _store;

    public ProductQueryHandlers(IStoreDataService store)
    {
        _store = store;
    }

    private static double ComputeAverageRating(int productId, Dictionary<int, List<Review>> reviewsByProduct)
    {
        return reviewsByProduct.TryGetValue(productId, out var rList) && rList.Count > 0
            ? Math.Round(rList.Average(r => r.Rating), 1)
            : 5.0;
    }

    private static ProductDto MapToDto(
        Product p,
        Dictionary<int, List<Review>> reviewsByProduct,
        HashSet<int> favs,
        HashSet<int> comps,
        HashSet<int> waitlist)
    {
        var reviews = reviewsByProduct.TryGetValue(p.Id, out var rList) ? rList : new List<Review>();

        return new ProductDto
        {
            Id = p.Id,
            Name = p.Name,
            Category = p.Category,
            Brand = ProductTypes.ResolveBrand(p),
            ProductType = ProductTypes.ResolveProductType(p),
            ReleaseYear = p.ReleaseYear,
            WarrantyMonths = p.WarrantyMonths,
            Tags = p.Tags.ToList(),
            ShortDescription = p.ShortDescription,
            FullDescription = p.FullDescription,
            Price = p.Price,
            StockQuantity = p.StockQuantity,
            ImageUrl = p.ImageUrl,
            Specifications = p.Specifications,
            IsFeatured = p.IsFeatured,
            HasLowStockDiscount = p.HasLowStockDiscount,
            DiscountPercent = p.DiscountPercent,
            EffectivePrice = p.EffectivePrice,
            IsOutOfStock = p.IsOutOfStock,
            AverageRating = reviews.Count > 0 ? Math.Round(reviews.Average(r => r.Rating), 1) : 5.0,
            ReviewsCount = reviews.Count,
            IsInFavorites = favs.Contains(p.Id),
            IsInComparison = comps.Contains(p.Id),
            IsInWaitlist = waitlist.Contains(p.Id)
        };
    }

    private (Dictionary<int, List<Review>> Reviews, HashSet<int> Favs, HashSet<int> Comps, HashSet<int> Waitlist) LoadLookupSets(string? currentUserId)
    {
        var reviewsByProduct = _store.GetAllReviews()
            .GroupBy(r => r.ProductId)
            .ToDictionary(g => g.Key, g => g.ToList());

        if (string.IsNullOrEmpty(currentUserId))
        {
            return (reviewsByProduct, new HashSet<int>(), new HashSet<int>(), new HashSet<int>());
        }

        var favs = _store.GetUserFavoriteProductIds(currentUserId).ToHashSet();
        var comps = _store.GetUserComparisonProductIds(currentUserId).ToHashSet();
        var waitlist = _store.GetUserWaitlist(currentUserId).Select(w => w.ProductId).ToHashSet();
        return (reviewsByProduct, favs, comps, waitlist);
    }

    private static IEnumerable<Product> ApplyProductFilters(
        IEnumerable<Product> source,
        Dictionary<int, List<Review>> reviewsByProduct,
        string? category = null,
        string? productType = null,
        string? searchQuery = null,
        bool onlyDiscounts = false,
        bool onlyInStock = false,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        IReadOnlyCollection<string>? brands = null,
        double? minRating = null,
        int? releaseYear = null,
        IReadOnlyCollection<string>? tags = null)
    {
        var products = source;

        if (!string.IsNullOrWhiteSpace(category) && category != "Все")
        {
            products = products.Where(p => p.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(productType) && productType != "Все")
        {
            products = products.Where(p => ProductTypes.ResolveProductType(p).Equals(productType.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var s = searchQuery.Trim();
            products = products.Where(p =>
                p.Name.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.ShortDescription.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                ProductTypes.ResolveBrand(p).Contains(s, StringComparison.OrdinalIgnoreCase) ||
                ProductTypes.ResolveProductType(p).Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.Tags.Any(t => t.Contains(s, StringComparison.OrdinalIgnoreCase)) ||
                p.Specifications.Values.Any(v => v.Contains(s, StringComparison.OrdinalIgnoreCase)));
        }

        if (onlyDiscounts)
        {
            products = products.Where(p => p.HasLowStockDiscount);
        }

        if (onlyInStock)
        {
            products = products.Where(p => !p.IsOutOfStock);
        }

        if (minPrice.HasValue)
        {
            products = products.Where(p => p.EffectivePrice >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            products = products.Where(p => p.EffectivePrice <= maxPrice.Value);
        }

        if (brands != null && brands.Count > 0)
        {
            var brandSet = new HashSet<string>(brands.Where(x => !string.IsNullOrWhiteSpace(x) && x != "Все").Select(x => x.Trim()), StringComparer.OrdinalIgnoreCase);
            if (brandSet.Count > 0)
            {
                products = products.Where(p => brandSet.Contains(ProductTypes.ResolveBrand(p)));
            }
        }

        if (minRating.HasValue)
        {
            products = products.Where(p => ComputeAverageRating(p.Id, reviewsByProduct) >= minRating.Value);
        }

        if (releaseYear.HasValue)
        {
            products = products.Where(p => p.ReleaseYear == releaseYear.Value);
        }

        if (tags != null && tags.Count > 0)
        {
            var requiredTags = tags.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).ToList();
            if (requiredTags.Count > 0)
            {
                products = products.Where(p => requiredTags.All(req => p.Tags.Any(t => t.Equals(req, StringComparison.OrdinalIgnoreCase))));
            }
        }

        return products;
    }

    public Task<List<ProductDto>> HandleAsync(GetProductsQuery query, CancellationToken cancellationToken = default)
    {
        var (reviewsByProduct, favs, comps, waitlist) = LoadLookupSets(query.CurrentUserId);

        var selectedBrands = new List<string>();
        if (query.Brands != null) selectedBrands.AddRange(query.Brands);
        if (!string.IsNullOrWhiteSpace(query.Brand) && query.Brand != "Все") selectedBrands.Add(query.Brand);

        var products = ApplyProductFilters(
            _store.GetAllProducts(),
            reviewsByProduct,
            category: query.Category,
            productType: query.ProductType,
            searchQuery: query.SearchQuery,
            onlyDiscounts: query.OnlyDiscounts,
            onlyInStock: query.OnlyInStock,
            minPrice: query.MinPrice,
            maxPrice: query.MaxPrice,
            brands: selectedBrands,
            minRating: query.MinRating,
            releaseYear: query.ReleaseYear,
            tags: query.Tags);

        var list = query.SortBy switch
        {
            "price_asc" => products.OrderBy(p => p.EffectivePrice).ToList(),
            "price_desc" => products.OrderByDescending(p => p.EffectivePrice).ToList(),
            "discount" => products.OrderByDescending(p => p.DiscountPercent).ThenBy(p => p.EffectivePrice).ToList(),
            "rating_desc" => products
                .OrderByDescending(p => ComputeAverageRating(p.Id, reviewsByProduct))
                .ThenByDescending(p => reviewsByProduct.TryGetValue(p.Id, out var r) ? r.Count : 0)
                .ThenBy(p => p.EffectivePrice)
                .ToList(),
            "newest" => products.OrderByDescending(p => p.ReleaseYear).ThenByDescending(p => p.Id).ToList(),
            _ => products.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.ReleaseYear).ThenBy(p => p.Id).ToList()
        };

        var dtos = list.Select(p => MapToDto(p, reviewsByProduct, favs, comps, waitlist)).ToList();
        return Task.FromResult(dtos);
    }

    public Task<CatalogFilterMetadataDto> HandleAsync(GetCatalogFacetsQuery query, CancellationToken cancellationToken = default)
    {
        var all = _store.GetAllProducts();
        var reviewsByProduct = _store.GetAllReviews()
            .GroupBy(r => r.ProductId)
            .ToDictionary(g => g.Key, g => g.ToList());
        var categories = all.Select(p => p.Category).Distinct().OrderBy(c => c).ToList();

        var selectedBrands = (query.Brands ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x) && x != "Все")
            .Select(x => x.Trim())
            .ToList();
        var selectedTags = (query.Tags ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .ToList();

        // Сначала считаем все подходящие товары целиком
        var exactMatches = ApplyProductFilters(
            all, reviewsByProduct,
            query.Category, query.ProductType, query.SearchQuery,
            query.OnlyDiscounts, query.OnlyInStock,
            query.MinPrice, query.MaxPrice,
            selectedBrands, query.MinRating, query.ReleaseYear, selectedTags).ToList();

        // Для каждого фильтра считаем доступные значения с учетом остальных выбранных условий
        var forTypes = ApplyProductFilters(
            all, reviewsByProduct,
            query.Category, null, query.SearchQuery,
            query.OnlyDiscounts, query.OnlyInStock,
            query.MinPrice, query.MaxPrice,
            selectedBrands, query.MinRating, query.ReleaseYear, selectedTags).ToList();

        var forBrands = ApplyProductFilters(
            all, reviewsByProduct,
            query.Category, query.ProductType, query.SearchQuery,
            query.OnlyDiscounts, query.OnlyInStock,
            query.MinPrice, query.MaxPrice,
            null, query.MinRating, query.ReleaseYear, selectedTags).ToList();

        var forYears = ApplyProductFilters(
            all, reviewsByProduct,
            query.Category, query.ProductType, query.SearchQuery,
            query.OnlyDiscounts, query.OnlyInStock,
            query.MinPrice, query.MaxPrice,
            selectedBrands, query.MinRating, null, selectedTags).ToList();

        var forPriceAndFlags = ApplyProductFilters(
            all, reviewsByProduct,
            query.Category, query.ProductType, query.SearchQuery,
            false, false,
            null, null,
            selectedBrands, query.MinRating, query.ReleaseYear, selectedTags).ToList();

        var forDiscounts = ApplyProductFilters(
            all, reviewsByProduct,
            query.Category, query.ProductType, query.SearchQuery,
            false, query.OnlyInStock,
            query.MinPrice, query.MaxPrice,
            selectedBrands, query.MinRating, query.ReleaseYear, selectedTags).ToList();

        var forInStock = ApplyProductFilters(
            all, reviewsByProduct,
            query.Category, query.ProductType, query.SearchQuery,
            query.OnlyDiscounts, false,
            query.MinPrice, query.MaxPrice,
            selectedBrands, query.MinRating, query.ReleaseYear, selectedTags).ToList();

        var productTypes = forTypes
            .GroupBy(ProductTypes.ResolveProductType)
            .Select(g => new FacetOptionDto(g.Key, g.Count()))
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Value)
            .ToList();

        var brands = forBrands
            .GroupBy(ProductTypes.ResolveBrand)
            .Select(g => new FacetOptionDto(g.Key, g.Count()))
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Value)
            .ToList();

        var years = forYears
            .GroupBy(p => p.ReleaseYear)
            .Select(g => new FacetOptionDto(g.Key.ToString(), g.Count()))
            .OrderByDescending(x => x.Value)
            .ToList();

        // Считаем сколько товаров останется, если докинуть каждый тег
        var allCandidateTags = all.SelectMany(p => p.Tags).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var tags = allCandidateTags
            .Select(tag =>
            {
                var isSelected = selectedTags.Any(st => st.Equals(tag, StringComparison.OrdinalIgnoreCase));
                var count = isSelected
                    ? exactMatches.Count
                    : exactMatches.Count(p => p.Tags.Any(t => t.Equals(tag, StringComparison.OrdinalIgnoreCase)));
                return new FacetOptionDto(tag, count);
            })
            .Where(x => x.Count > 0)
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Value)
            .ToList();

        var minPrice = forPriceAndFlags.Count > 0 ? Math.Floor(forPriceAndFlags.Min(p => p.EffectivePrice) / 1000m) * 1000m : 0m;
        var maxPrice = forPriceAndFlags.Count > 0 ? Math.Ceiling(forPriceAndFlags.Max(p => p.EffectivePrice) / 1000m) * 1000m : 400000m;

        return Task.FromResult(new CatalogFilterMetadataDto
        {
            Categories = categories,
            ProductTypes = productTypes,
            Brands = brands,
            Years = years,
            Tags = tags,
            CatalogMinPrice = minPrice,
            CatalogMaxPrice = maxPrice,
            DiscountsCount = forDiscounts.Count(p => p.HasLowStockDiscount),
            InStockCount = forInStock.Count(p => !p.IsOutOfStock),
            FilteredCount = exactMatches.Count
        });
    }

    public Task<ProductDetailsDto?> HandleAsync(GetProductByIdQuery query, CancellationToken cancellationToken = default)
    {
        var p = _store.GetProductById(query.ProductId);
        if (p == null) return Task.FromResult<ProductDetailsDto?>(null);

        var (reviewsByProduct, favs, comps, waitlist) = LoadLookupSets(query.CurrentUserId);
        var dto = MapToDto(p, reviewsByProduct, favs, comps, waitlist);
        var reviews = reviewsByProduct.TryGetValue(p.Id, out var rList)
            ? rList.OrderByDescending(r => r.CreatedAt).ToList()
            : new List<Review>();

        var resolvedType = ProductTypes.ResolveProductType(p);
        var similar = _store.GetAllProducts()
            .Where(x => x.Id != p.Id && (ProductTypes.ResolveProductType(x) == resolvedType || x.Category == p.Category))
            .OrderByDescending(x => ProductTypes.ResolveProductType(x) == resolvedType)
            .ThenByDescending(x => x.Category == p.Category)
            .Take(4)
            .Select(x => MapToDto(x, reviewsByProduct, favs, comps, waitlist))
            .ToList();

        return Task.FromResult<ProductDetailsDto?>(new ProductDetailsDto
        {
            Product = dto,
            Reviews = reviews,
            SimilarProducts = similar
        });
    }

    public Task<List<string>> HandleAsync(GetCategoriesQuery query, CancellationToken cancellationToken = default)
    {
        var cats = _store.GetAllProducts()
            .Select(p => p.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToList();
        return Task.FromResult(cats);
    }

    public Task<List<ProductDto>> HandleAsync(GetFavoritesQuery query, CancellationToken cancellationToken = default)
    {
        var (reviewsByProduct, favs, comps, waitlist) = LoadLookupSets(query.UserId);
        var products = _store.GetAllProducts()
            .Where(p => favs.Contains(p.Id))
            .Select(p => MapToDto(p, reviewsByProduct, favs, comps, waitlist))
            .ToList();
        return Task.FromResult(products);
    }

    public Task<List<ProductDto>> HandleAsync(GetComparisonQuery query, CancellationToken cancellationToken = default)
    {
        var (reviewsByProduct, favs, comps, waitlist) = LoadLookupSets(query.UserId);
        var compIds = _store.GetUserComparisonProductIds(query.UserId);
        var allById = _store.GetAllProducts().ToDictionary(p => p.Id);
        var products = compIds
            .Where(id => allById.ContainsKey(id))
            .Select(id => MapToDto(allById[id], reviewsByProduct, favs, comps, waitlist))
            .ToList();
        return Task.FromResult(products);
    }

    public Task<ComparisonPageDto> HandleAsync(GetComparisonGroupsQuery query, CancellationToken cancellationToken = default)
    {
        var (reviewsByProduct, favs, comps, waitlist) = LoadLookupSets(query.UserId);
        var allProducts = _store.GetAllProducts();
        var allById = allProducts.ToDictionary(p => p.Id);
        var orderedIds = _store.GetUserComparisonProductIds(query.UserId);

        var selectedDtos = orderedIds
            .Where(id => allById.ContainsKey(id))
            .Select(id => MapToDto(allById[id], reviewsByProduct, favs, comps, waitlist))
            .ToList();

        var groups = selectedDtos
            .GroupBy(p => p.ProductType)
            .Select(g =>
            {
                var groupIds = g.Select(x => x.Id).ToHashSet();
                var suggested = allProducts
                    .Where(p => !groupIds.Contains(p.Id) &&
                                ProductTypes.ResolveProductType(p).Equals(g.Key, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(p => !p.IsOutOfStock)
                    .ThenByDescending(p => p.IsFeatured)
                    .Take(4)
                    .Select(p => MapToDto(p, reviewsByProduct, favs, comps, waitlist))
                    .ToList();

                return new ComparisonGroupDto
                {
                    ProductType = g.Key,
                    Products = g.ToList(),
                    SuggestedProducts = suggested
                };
            })
            .ToList();

        var activeType = !string.IsNullOrWhiteSpace(query.SelectedType) &&
                         groups.Any(g => g.ProductType.Equals(query.SelectedType, StringComparison.OrdinalIgnoreCase))
            ? groups.First(g => g.ProductType.Equals(query.SelectedType, StringComparison.OrdinalIgnoreCase)).ProductType
            : groups.FirstOrDefault()?.ProductType;

        return Task.FromResult(new ComparisonPageDto
        {
            Groups = groups,
            ActiveType = activeType
        });
    }

    public Task<List<ProductDto>> HandleAsync(GetWaitlistQuery query, CancellationToken cancellationToken = default)
    {
        var (reviewsByProduct, favs, comps, waitlist) = LoadLookupSets(query.UserId);
        var products = _store.GetAllProducts()
            .Where(p => waitlist.Contains(p.Id))
            .Select(p => MapToDto(p, reviewsByProduct, favs, comps, waitlist))
            .ToList();
        return Task.FromResult(products);
    }
}

public class CartQueryHandler : IQueryHandler<GetCartQuery, CartDto>
{
    private readonly IStoreDataService _store;

    public CartQueryHandler(IStoreDataService store)
    {
        _store = store;
    }

    public Task<CartDto> HandleAsync(GetCartQuery query, CancellationToken cancellationToken = default)
    {
        var cart = _store.GetCart(query.UserId);
        var dto = new CartDto
        {
            UserId = cart.UserId,
            Items = cart.Items.ToList(),
            TotalItemsCount = cart.TotalItemsCount,
            TotalAmount = cart.TotalAmount
        };
        return Task.FromResult(dto);
    }
}

public class OrderQueryHandlers :
    IQueryHandler<GetUserOrdersQuery, List<OrderDto>>,
    IQueryHandler<GetAllOrdersQuery, List<OrderDto>>,
    IQueryHandler<GetOrderByIdQuery, OrderDto?>
{
    private readonly IStoreDataService _store;

    public OrderQueryHandlers(IStoreDataService store)
    {
        _store = store;
    }

    private static OrderDto MapOrderToDto(Order o) => new()
    {
        Id = o.Id,
        OrderNumber = o.OrderNumber,
        UserId = o.UserId,
        CustomerName = o.CustomerName,
        CustomerPhone = o.CustomerPhone,
        ShippingAddress = o.ShippingAddress,
        DeliveryMethod = o.DeliveryMethod,
        PaymentMethod = o.PaymentMethod,
        Comment = o.Comment,
        PromoCode = o.PromoCode,
        SubtotalAmount = o.SubtotalAmount,
        DiscountAmount = o.DiscountAmount,
        ShippingCost = o.ShippingCost,
        Status = o.Status,
        TotalAmount = o.TotalAmount,
        CreatedAt = o.CreatedAt,
        Items = o.Items.Select(i => new OrderItemDto
        {
            ProductId = i.ProductId,
            ProductName = i.ProductName,
            ProductImage = i.ProductImage,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity,
            TotalPrice = i.TotalPrice
        }).ToList(),
        StatusHistory = o.StatusHistory.Select(h => new OrderStatusHistoryItemDto
        {
            Status = h.Status,
            Note = h.Note,
            ChangedAt = h.ChangedAt
        }).ToList()
    };

    public Task<List<OrderDto>> HandleAsync(GetUserOrdersQuery query, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.GetUserOrders(query.UserId).Select(MapOrderToDto).ToList());
    }

    public Task<List<OrderDto>> HandleAsync(GetAllOrdersQuery query, CancellationToken cancellationToken = default)
    {
        var orders = _store.GetAllOrders();
        if (!string.IsNullOrEmpty(query.StatusFilter) && query.StatusFilter != "Все")
        {
            orders = orders.Where(o => o.Status == query.StatusFilter).ToList();
        }
        return Task.FromResult(orders.Select(MapOrderToDto).ToList());
    }

    public Task<OrderDto?> HandleAsync(GetOrderByIdQuery query, CancellationToken cancellationToken = default)
    {
        var order = _store.GetOrderById(query.OrderId);
        return Task.FromResult(order == null ? null : MapOrderToDto(order));
    }
}

public class NotificationQueryHandlers :
    IQueryHandler<GetNotificationsQuery, List<NotificationDto>>,
    IQueryHandler<GetUnreadNotificationsCountQuery, int>
{
    private readonly IStoreDataService _store;

    public NotificationQueryHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<List<NotificationDto>> HandleAsync(GetNotificationsQuery query, CancellationToken cancellationToken = default)
    {
        var items = _store.GetUserNotifications(query.UserId)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                UserId = n.UserId,
                Title = n.Title,
                Message = n.Message,
                LinkUrl = n.LinkUrl,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            })
            .ToList();
        return Task.FromResult(items);
    }

    public Task<int> HandleAsync(GetUnreadNotificationsCountQuery query, CancellationToken cancellationToken = default)
    {
        var count = _store.GetUserNotifications(query.UserId).Count(n => !n.IsRead);
        return Task.FromResult(count);
    }
}

public class UserQueryHandlers :
    IQueryHandler<GetAllUsersQuery, List<UserDto>>,
    IQueryHandler<GetUserByIdQuery, UserDto?>,
    IQueryHandler<GetAllRolesQuery, List<string>>
{
    private readonly IStoreDataService _store;

    public UserQueryHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<List<UserDto>> HandleAsync(GetAllUsersQuery query, CancellationToken cancellationToken = default)
    {
        var users = _store.GetAllUsers().Select(u => new UserDto
        {
            Id = u.Id,
            Email = u.Email,
            FullName = u.FullName,
            Phone = u.Phone,
            Role = u.Role,
            Roles = u.GetEffectiveRoles(),
            CreatedAt = u.CreatedAt
        }).ToList();

        return Task.FromResult(users);
    }

    public Task<UserDto?> HandleAsync(GetUserByIdQuery query, CancellationToken cancellationToken = default)
    {
        var u = _store.GetUserById(query.UserId);
        if (u == null) return Task.FromResult<UserDto?>(null);

        return Task.FromResult<UserDto?>(new UserDto
        {
            Id = u.Id,
            Email = u.Email,
            FullName = u.FullName,
            Phone = u.Phone,
            Role = u.Role,
            Roles = u.GetEffectiveRoles(),
            CreatedAt = u.CreatedAt
        });
    }

    public Task<List<string>> HandleAsync(GetAllRolesQuery query, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_store.GetAllRoles());
    }
}

public class ReviewQueryHandlers : IQueryHandler<GetAllReviewsQuery, List<ReviewAdminDto>>
{
    private readonly IStoreDataService _store;

    public ReviewQueryHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<List<ReviewAdminDto>> HandleAsync(GetAllReviewsQuery query, CancellationToken cancellationToken = default)
    {
        var products = _store.GetAllProducts().ToDictionary(p => p.Id);
        var reviews = _store.GetAllReviews().AsEnumerable();

        reviews = query.Filter switch
        {
            "unanswered" => reviews.Where(r => string.IsNullOrEmpty(r.ModeratorReply)),
            "answered" => reviews.Where(r => !string.IsNullOrEmpty(r.ModeratorReply)),
            "low" => reviews.Where(r => r.Rating <= 3),
            _ => reviews
        };

        var result = reviews.Select(r =>
        {
            products.TryGetValue(r.ProductId, out var p);
            return new ReviewAdminDto
            {
                Id = r.Id,
                ProductId = r.ProductId,
                ProductName = p?.Name ?? $"Товар #{r.ProductId}",
                ProductImageUrl = p?.ImageUrl ?? string.Empty,
                ProductCategory = p?.Category ?? string.Empty,
                UserId = r.UserId,
                UserName = r.UserName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt,
                ModeratorReply = r.ModeratorReply,
                ModeratorName = r.ModeratorName,
                ModeratorReplyAt = r.ModeratorReplyAt
            };
        }).ToList();

        return Task.FromResult(result);
    }
}

public class ChatQueryHandlers : IQueryHandler<GetChatMessagesQuery, List<ChatMessageDto>>
{
    private readonly IStoreDataService _store;

    public ChatQueryHandlers(IStoreDataService store)
    {
        _store = store;
    }

    public Task<List<ChatMessageDto>> HandleAsync(GetChatMessagesQuery query, CancellationToken cancellationToken = default)
    {
        var list = _store.GetChatMessages(query.SupportOnly)
            .Select(m => new ChatMessageDto
            {
                Id = m.Id,
                SenderId = m.SenderId,
                SenderName = m.SenderName,
                SenderRole = m.SenderRole,
                Message = m.Message,
                RelatedOrderNumber = m.RelatedOrderNumber,
                IsSupportTicket = m.IsSupportTicket,
                IsResolved = m.IsResolved,
                ReplyToMessageId = m.ReplyToMessageId,
                ReplyToAuthor = m.ReplyToAuthor,
                ReplyToPreview = m.ReplyToPreview,
                Timestamp = m.Timestamp
            })
            .ToList();
        return Task.FromResult(list);
    }
}

