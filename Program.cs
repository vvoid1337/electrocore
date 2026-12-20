using Microsoft.AspNetCore.Authentication.Cookies;
using OnlineStore.CQRS;
using OnlineStore.CQRS.Commands;
using OnlineStore.CQRS.Handlers;
using OnlineStore.CQRS.Queries;
using OnlineStore.Hubs;
using OnlineStore.Models.Domain;
using OnlineStore.Services.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

// Заголовок для AJAX-запросов через fetch, чтобы [ValidateAntiForgeryToken] не ругался
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});

builder.Services.AddSignalR();

// Обычная куки-авторизация без Identity, роли храним прямо в claims
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
    });

// Хранилище в памяти держим синглтоном, иначе данные сбросятся между запросами
builder.Services.AddSingleton<IStoreDataService, InMemoryStoreDataService>();

// CQRS: диспетчер и регистрация всех хендлеров команд/запросов
builder.Services.AddScoped<IDispatcher, Dispatcher>();

builder.Services.AddScoped<ICommandHandler<CreateOrderCommand, CreateOrderResult>, CreateOrderCommandHandler>();
builder.Services.AddScoped<ICommandHandler<CancelOrderCommand, OrderActionResult>, CancelOrderCommandHandler>();
builder.Services.AddScoped<ICommandHandler<PayOrderCommand, OrderActionResult>, PayOrderCommandHandler>();
builder.Services.AddScoped<ICommandHandler<UpdateProductStockCommand, bool>, UpdateProductStockCommandHandler>();
builder.Services.AddScoped<ICommandHandler<UpdateProductStockWithNotificationsCommand, List<string>>, UpdateProductStockCommandHandler>();
builder.Services.AddScoped<ICommandHandler<CreateProductCommand, Product>, CreateProductCommandHandler>();
builder.Services.AddScoped<ICommandHandler<UpdateProductCommand, bool>, UpdateProductCommandHandler>();
builder.Services.AddScoped<ICommandHandler<DeleteProductCommand, bool>, DeleteProductCommandHandler>();
builder.Services.AddScoped<ICommandHandler<UpdateOrderStatusCommand, bool>, UpdateOrderStatusCommandHandler>();
builder.Services.AddScoped<ICommandHandler<EditOrderCommand, OrderActionResult>, EditOrderCommandHandler>();
builder.Services.AddScoped<ICommandHandler<DeleteOrderCommand, bool>, DeleteOrderCommandHandler>();

builder.Services.AddScoped<ICommandHandler<AddToCartCommand, Cart>, CartCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<UpdateCartItemQuantityCommand, Cart>, CartCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<RemoveFromCartCommand, Cart>, CartCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<ClearCartCommand, Cart>, CartCommandHandlers>();

builder.Services.AddScoped<ICommandHandler<ToggleFavoriteCommand, bool>, ToggleFavoriteCommandHandler>();
builder.Services.AddScoped<ICommandHandler<ToggleComparisonCommand, bool>, ComparisonCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<ClearComparisonCommand, bool>, ComparisonCommandHandlers>();

builder.Services.AddScoped<ICommandHandler<AddToWaitlistCommand, bool>, WaitlistCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<RemoveFromWaitlistCommand, bool>, WaitlistCommandHandlers>();

builder.Services.AddScoped<ICommandHandler<AddReviewCommand, Review>, ReviewCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<ReplyReviewCommand, bool>, ReviewCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<DeleteReviewCommand, bool>, ReviewCommandHandlers>();

builder.Services.AddScoped<ICommandHandler<MarkNotificationReadCommand, bool>, NotificationCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<MarkNotificationsReadBatchCommand, bool>, NotificationCommandHandlers>();

builder.Services.AddScoped<ICommandHandler<UpdateUserRoleCommand, bool>, UserCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<AddUserRoleCommand, (bool Success, string? Error)>, UserCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<RemoveUserRoleCommand, (bool Success, string? Error)>, UserCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<CreateRoleCommand, (bool Success, string? Error)>, UserCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<DeleteRoleCommand, (bool Success, string? Error)>, UserCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<DeleteUserCommand, bool>, UserCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<RegisterUserCommand, (bool Success, string? Error, User? User)>, UserCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<ResetPasswordCommand, (bool Success, string? Error)>, UserCommandHandlers>();

builder.Services.AddScoped<ICommandHandler<SendChatMessageCommand, ChatMessage>, ChatCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<DeleteChatMessageCommand, bool>, ChatCommandHandlers>();
builder.Services.AddScoped<ICommandHandler<ToggleChatMessageResolvedCommand, bool>, ChatCommandHandlers>();

builder.Services.AddScoped<IQueryHandler<GetProductsQuery, List<ProductDto>>, ProductQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetCatalogFacetsQuery, CatalogFilterMetadataDto>, ProductQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetProductByIdQuery, ProductDetailsDto?>, ProductQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetCategoriesQuery, List<string>>, ProductQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetFavoritesQuery, List<ProductDto>>, ProductQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetComparisonQuery, List<ProductDto>>, ProductQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetComparisonGroupsQuery, ComparisonPageDto>, ProductQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetWaitlistQuery, List<ProductDto>>, ProductQueryHandlers>();

builder.Services.AddScoped<IQueryHandler<GetCartQuery, CartDto>, CartQueryHandler>();

builder.Services.AddScoped<IQueryHandler<GetUserOrdersQuery, List<OrderDto>>, OrderQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetAllOrdersQuery, List<OrderDto>>, OrderQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetOrderByIdQuery, OrderDto?>, OrderQueryHandlers>();

builder.Services.AddScoped<IQueryHandler<GetNotificationsQuery, List<NotificationDto>>, NotificationQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetUnreadNotificationsCountQuery, int>, NotificationQueryHandlers>();

builder.Services.AddScoped<IQueryHandler<GetAllUsersQuery, List<UserDto>>, UserQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetUserByIdQuery, UserDto?>, UserQueryHandlers>();
builder.Services.AddScoped<IQueryHandler<GetAllRolesQuery, List<string>>, UserQueryHandlers>();

builder.Services.AddScoped<IQueryHandler<GetAllReviewsQuery, List<ReviewAdminDto>>, ReviewQueryHandlers>();

builder.Services.AddScoped<IQueryHandler<GetChatMessagesQuery, List<ChatMessageDto>>, ChatQueryHandlers>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Базовые заголовки безопасности от кликджекинга и MIME-сниффинга
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    await next();
});

app.UseHttpsRedirection();
app.UseResponseCompression();
// Кэшируем статику (картинки, css, js) на неделю
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers.CacheControl = "public,max-age=604800";
    }
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapHub<ChatHub>("/chatHub");

// Сразу открываем каталог как главную страницу магазина
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Catalog}/{action=Index}/{id?}");

app.Run();
