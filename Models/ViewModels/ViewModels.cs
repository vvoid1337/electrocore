using System.ComponentModel.DataAnnotations;
using OnlineStore.CQRS.Queries;
using OnlineStore.Models.Domain;

namespace OnlineStore.Models.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Пожалуйста, введите Email")]
    [EmailAddress(ErrorMessage = "Некорректный формат Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Пожалуйста, введите пароль")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = true;
    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Пожалуйста, укажите имя и фамилию")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Имя должно содержать от 2 до 100 символов")]
    [RegularExpression(@"^[a-zA-Zа-яА-ЯёЁ\s\-']+$", ErrorMessage = "Имя может содержать только буквы, дефис и пробелы")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Пожалуйста, введите адрес электронной почты")]
    [EmailAddress(ErrorMessage = "Некорректный формат адреса электронной почты")]
    [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Введите действующий Email (например, name@example.com)")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Пожалуйста, укажите номер телефона")]
    [RegularExpression(@"^(\+7|8)?[\s\-]?\(?[489][0-9]{2}\)?[\s\-]?[0-9]{3}[\s\-]?[0-9]{2}[\s\-]?[0-9]{2}$", ErrorMessage = "Введите корректный номер телефона РФ (+7 (999) 123-45-67)")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Придумайте надежный пароль")]
    [StringLength(50, MinimumLength = 6, ErrorMessage = "Пароль должен содержать от 6 до 50 символов")]
    [RegularExpression(@"^(?=.*[a-zA-Zа-яА-ЯёЁ])(?=.*\d).+$", ErrorMessage = "Пароль должен содержать как минимум одну букву и одну цифру")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Пожалуйста, повторите пароль")]
    [Compare("Password", ErrorMessage = "Введенные пароли не совпадают")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Range(typeof(bool), "true", "true", ErrorMessage = "Необходимо подтвердить согласие с условиями обслуживания")]
    public bool AgreeToTerms { get; set; } = true;
}

public class ForgotPasswordViewModel
{
    [Required(ErrorMessage = "Укажите ваш регистрационный Email")]
    [EmailAddress(ErrorMessage = "Некорректный формат Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Придумайте новый пароль")]
    [StringLength(50, MinimumLength = 6, ErrorMessage = "Пароль должен содержать от 6 символов")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Повторите новый пароль")]
    [Compare("NewPassword", ErrorMessage = "Пароли не совпадают")]
    [DataType(DataType.Password)]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public class CheckoutViewModel
{
    [Required(ErrorMessage = "Пожалуйста, укажите имя получателя")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Имя должно быть не короче 2 символов")]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите номер телефона для связи")]
    [RegularExpression(@"^(\+7|7|8)?[\s\-]?\(?[0-9]{3}\)?[\s\-]?[0-9]{3}[\s\-]?[0-9]{2}[\s\-]?[0-9]{2}$", ErrorMessage = "Введите корректный номер телефона (+7 (999) 123-45-67)")]
    public string CustomerPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите адрес доставки (город, улица, дом, квартира)")]
    [StringLength(250, MinimumLength = 5, ErrorMessage = "Адрес должен содержать от 5 до 250 символов")]
    public string ShippingAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Выберите способ оплаты")]
    public string PaymentMethod { get; set; } = "Картой онлайн";

    public string DeliveryMethod { get; set; } = DeliveryMethods.Courier;

    public string? PromoCode { get; set; }

    [StringLength(500, ErrorMessage = "Комментарий не должен превышать 500 символов")]
    public string? Comment { get; set; }

    public CartDto? Cart { get; set; }
}

public class ProfileViewModel
{
    public UserDto User { get; set; } = new();
    public List<OrderDto> Orders { get; set; } = new();
    public List<ProductDto> Favorites { get; set; } = new();
    public List<ProductDto> Waitlist { get; set; } = new();
    public List<NotificationDto> Notifications { get; set; } = new();
    public List<PromoCodeInfo> AvailablePromos { get; set; } = new();

    public decimal TotalSpent => Orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TotalAmount);

    public string LoyaltyTier => TotalSpent switch
    {
        >= 150000m => "ELECTROCORE VIP",
        >= 50000m => "Продвинутый",
        _ => "Базовый"
    };

    public string? NextLoyaltyTier => TotalSpent switch
    {
        < 50000m => "Продвинутый",
        < 150000m => "ELECTROCORE VIP",
        _ => null
    };

    public decimal AmountToNextTier => TotalSpent switch
    {
        < 50000m => 50000m - TotalSpent,
        < 150000m => 150000m - TotalSpent,
        _ => 0m
    };

    public int LoyaltyProgressPercent => TotalSpent switch
    {
        >= 150000m => 100,
        >= 50000m => (int)Math.Min(99, Math.Round((TotalSpent - 50000m) / 100000m * 100m)),
        _ => (int)Math.Min(99, Math.Round(TotalSpent / 50000m * 100m))
    };
}

public class AdminDashboardViewModel
{
    public List<OrderDto> Orders { get; set; } = new();
    public List<ProductDto> Products { get; set; } = new();
    public List<UserDto> Users { get; set; } = new();
    public List<ReviewAdminDto> Reviews { get; set; } = new();
    public List<ChatMessageDto> SupportMessages { get; set; } = new();

    public decimal TotalRevenue => Orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.TotalAmount);
    public decimal AverageOrderValue
    {
        get
        {
            var valid = Orders.Where(o => o.Status != OrderStatus.Cancelled).ToList();
            return valid.Count > 0 ? Math.Round(valid.Average(o => o.TotalAmount), 0) : 0m;
        }
    }
    public int PendingOrdersCount => Orders.Count(o => o.Status == OrderStatus.New || o.Status == OrderStatus.Processing);
    public List<ProductDto> LowStockProducts => Products.Where(p => p.StockQuantity < 3).ToList();
    public int UnansweredReviewsCount => Reviews.Count(r => string.IsNullOrEmpty(r.ModeratorReply));
    public int OpenSupportTicketsCount => SupportMessages.Count(m => m.IsSupportTicket && !m.IsResolved);
}

public class AdminOrderEditViewModel
{
    [Required]
    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите имя получателя")]
    [StringLength(100, MinimumLength = 2)]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите телефон")]
    [StringLength(30, MinimumLength = 5)]
    public string CustomerPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите адрес доставки")]
    [StringLength(250, MinimumLength = 3)]
    public string ShippingAddress { get; set; } = string.Empty;

    [Required]
    public string DeliveryMethod { get; set; } = DeliveryMethods.Courier;

    [Required]
    public string PaymentMethod { get; set; } = "Картой онлайн";

    [StringLength(500)]
    public string? Comment { get; set; }

    [Required]
    public string Status { get; set; } = OrderStatus.New;
}

public class AdminProductEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите название товара")]
    [StringLength(160, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите категорию")]
    public string Category { get; set; } = string.Empty;

    public string? Brand { get; set; }
    public string? ProductType { get; set; }

    [Range(2015, 2030, ErrorMessage = "Некорректный год выхода")]
    public int ReleaseYear { get; set; } = 2025;

    [Range(0, 120, ErrorMessage = "Срок гарантии от 0 до 120 мес.")]
    public int WarrantyMonths { get; set; } = 12;

    public string? TagsText { get; set; }

    [Required(ErrorMessage = "Укажите краткое описание")]
    public string ShortDescription { get; set; } = string.Empty;

    public string FullDescription { get; set; } = string.Empty;

    [Range(1, 10000000, ErrorMessage = "Цена должна быть больше 0")]
    public decimal Price { get; set; }

    [Range(0, 100000, ErrorMessage = "Остаток не может быть отрицательным")]
    public int StockQuantity { get; set; }

    public string ImageUrl { get; set; } = "/images/products/iphone-16-pro-natural.jpg";
    public bool IsFeatured { get; set; }
    public string? SpecificationsText { get; set; }
}

