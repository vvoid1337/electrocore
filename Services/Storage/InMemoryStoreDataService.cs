using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using OnlineStore.Models.Domain;

namespace OnlineStore.Services.Storage;

public class InMemoryStoreDataService : IStoreDataService
{
    // Один лок на все коллекции в памяти, чтобы при параллельных запросах ничего не разъехалось
    private readonly object _lock = new();

    private readonly List<Product> _products = new();
    private readonly List<User> _users = new();
    private readonly List<string> _roles = [UserRoles.Admin, UserRoles.Moderator, UserRoles.Customer];
    private readonly List<Review> _reviews = new();
    private readonly Dictionary<string, Cart> _carts = new();
    private readonly List<Order> _orders = new();
    private readonly List<NotificationItem> _notifications = new();
    private readonly List<FavoriteItem> _favorites = new();
    private readonly List<WaitlistItem> _waitlist = new();
    private readonly Dictionary<string, List<int>> _comparisons = new();
    private readonly List<ChatMessage> _chatMessages = new();
    private readonly List<PromoCodeInfo> _promoCodes =
    [
        new PromoCodeInfo
        {
            Code = "WELCOME10",
            Description = "Скидка 10% на первый заказ от 3 000 ₽",
            DiscountPercent = 10,
            MinOrderAmount = 3000m
        },
        new PromoCodeInfo
        {
            Code = "ELECTRO15",
            Description = "Скидка 15% на технику от 50 000 ₽",
            DiscountPercent = 15,
            MinOrderAmount = 50000m
        },
        new PromoCodeInfo
        {
            Code = "FREESHIP",
            Description = "Бесплатная курьерская доставка на любой заказ",
            DiscountPercent = 0,
            FreeShipping = true,
            MinOrderAmount = 0m
        }
    ];

    private int _orderCounter = 1008;

    public InMemoryStoreDataService()
    {
        SeedData();
    }

    private static readonly byte[] StaticSalt = Encoding.UTF8.GetBytes("ElectroCore_PBKDF2_Salt_2026_Secure_Key_!#9");

    // Хэшируем пароли через PBKDF2 и сравниваем за константное время
    public static string HashPassword(string password)
    {
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            StaticSalt,
            iterations: 100_000,
            HashAlgorithmName.SHA256,
            outputLength: 32);
        return Convert.ToBase64String(hash);
    }

    public static bool VerifyPassword(string inputPassword, string storedHash)
    {
        var inputHash = HashPassword(inputPassword);
        byte[] a = Convert.FromBase64String(inputHash);
        byte[] b = Convert.FromBase64String(storedHash);
        if (a.Length != b.Length) return false;
        return CryptographicOperations.FixedTimeEquals(a, b);
    }

    private void SeedData()
    {

        var adminUser = new User
        {
            Id = "user-admin-01",
            Email = "admin@store.local",
            PasswordHash = HashPassword("Admin123!"),
            FullName = "Александр Волков",
            Phone = "+7 (999) 000-00-01",
            Role = UserRoles.Admin,
            CreatedAt = DateTime.UtcNow.AddMonths(-6)
        };

        var modUser = new User
        {
            Id = "user-mod-01",
            Email = "moderator@store.local",
            PasswordHash = HashPassword("Mod123!"),
            FullName = "Роман Белов",
            Phone = "+7 (999) 000-00-02",
            Role = UserRoles.Moderator,
            CreatedAt = DateTime.UtcNow.AddMonths(-4)
        };

        var clientUser = new User
        {
            Id = "user-client-01",
            Email = "user@store.local",
            PasswordHash = HashPassword("User123!"),
            FullName = "Иван Морозов",
            Phone = "+7 (999) 123-45-67",
            Role = UserRoles.Customer,
            CreatedAt = DateTime.UtcNow.AddMonths(-2)
        };

        _users.AddRange([adminUser, modUser, clientUser]);

        _products.AddRange([
            new Product
            {
                Id = 1,
                Name = "Apple iPhone 16 Pro Max 256GB Natural Titanium",
                Category = "Смартфоны и гаджеты",
                Brand = "Apple",
                ProductType = ProductTypes.Smartphones,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["OLED", "120+ Гц", "Титан", "5G", "AI", "USB-C", "Влагозащита"],
                ShortDescription = "Флагманский 3-нм процессор Apple A18 Pro, кнопка Camera Control, дисплей Super Retina XDR 6.9\" 120 Гц и корпус из титана Grade 5.",
                FullDescription = "Apple iPhone 16 Pro Max — флагман в классическом матовом титане Natural Titanium. Оснащен мощным чипсетом Apple A18 Pro на 3-нм техпроцессе 2-го поколения с улучшенным 16-ядерным Neural Engine для функций Apple Intelligence. Новая сенсорная кнопка Camera Control позволяет мгновенно настраивать экспозицию и зум. Основная 48 Мп камера Fusion дополнена новым 48 Мп ультраширокоугольным сенсором и 5x тетрапризменным телефотообъективом.",
                Price = 114990m,
                StockQuantity = 8,
                ImageUrl = "/images/products/iphone-16-pro-natural.jpg",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Экран"] = "6.9\" Super Retina XDR OLED (2868x1320), 120Hz ProMotion LTPO, Dynamic Island, до 2000 нит",
                    ["Процессор"] = "Apple A18 Pro (3 нм TSMC, 6 ядер CPU, 6 ядер GPU с аппаратным рейтрейсингом, 16-core Neural Engine)",
                    ["Память"] = "8 GB LPDDR5X / 256 GB NVMe",
                    ["Камеры"] = "48 MP Fusion (f/1.78, OIS Sensor-Shift 2-го пок.) + 48 MP Ultra-Wide + 12 MP 5x Тетрапризма (f/2.8)",
                    ["Корпус и защита"] = "Титан Grade 5 (Natural Titanium), стекло Ceramic Shield последнего поколения, IP68",
                    ["Аккумулятор и зарядка"] = "4685 мА·ч (до 33 ч видео), MagSafe 25W, проводная зарядка USB-C 3.0",
                    ["Связь и ИИ"] = "5G, Wi-Fi 7, Bluetooth 5.3, NFC, Apple Intelligence"
                }
            },
            new Product
            {
                Id = 2,
                Name = "ASUS ROG Zephyrus G16 OLED (Core Ultra 9 285H, RTX 4090)",
                Category = "Ноутбуки и ПК",
                Brand = "ASUS",
                ProductType = ProductTypes.Laptops,
                ReleaseYear = 2025,
                WarrantyMonths = 24,
                Tags = ["OLED", "120+ Гц", "Игровой", "AI", "USB-C"],
                ShortDescription = "Тонкий корпус CNC 1.49 см, экран ROG Nebula OLED 2.5K 240 Гц 0.2 мс, Intel Core Ultra 9 285H и флагманская видеокарта RTX 4090 16GB.",
                FullDescription = "ASUS ROG Zephyrus G16 сочетает эталонную портативность и исключительную производительность для профессионального видеомонтажа, 3D-моделирования и современных игр. Внутри установлен процессор Intel Core Ultra 9 285H со встроенным NPU-ускорителем ИИ и видеокарта GeForce RTX 4090 Laptop с 16 ГБ видеопамяти. Дисплей ROG Nebula OLED 2.5K с частотой 240 Гц и временем отклика 0.2 мс охватывает 100% цветового пространства DCI-P3 и сертифицирован VESA DisplayHDR True Black 500.",
                Price = 279990m,
                StockQuantity = 2,
                ImageUrl = "/images/products/asus-rog-zephyrus-g16.png",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Экран"] = "16\" 2.5K (2560x1600) ROG Nebula OLED 240Hz, 0.2ms, 100% DCI-P3, HDR True Black 500",
                    ["Процессор"] = "Intel Core Ultra 9 285H (16 ядер / 16 потоков, до 5.4 ГГц, встроенный NPU)",
                    ["Видеокарта"] = "NVIDIA GeForce RTX 4090 Laptop 16GB GDDR6 (125W TGP с Dynamic Boost)",
                    ["Память"] = "32 GB LPDDR5X-7500 / SSD 2048 GB PCIe 4.0 NVMe",
                    ["Вес и габариты"] = "1.85 кг, толщина 1.49 см, цельнофрезерованный алюминиевый корпус CNC",
                    ["Интерфейсы"] = "Thunderbolt 4, USB-C 3.2 Gen2 (DP/PD), 2x USB-A, HDMI 2.1, SD UHS-II, Wi-Fi 6E",
                    ["Автономность"] = "Батарея 90 Вт·ч (до 11 ч офисной работы), зарядка Type-C 100W PD и адаптер 240W"
                }
            },
            new Product
            {
                Id = 3,
                Name = "Беспроводные наушники Sony WH-1000XM5 ANC Black",
                Category = "Аудио и наушники",
                Brand = "Sony",
                ProductType = ProductTypes.Headphones,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["ANC", "Hi-Res", "USB-C", "Bluetooth"],
                ShortDescription = "Флагманское шумоподавление Auto NC Optimizer, два процессора QN1+V1, 8 микрофонов, поддержка кодека LDAC Hi-Res и до 30 ч работы.",
                FullDescription = "Sony WH-1000XM5 задают эталон тишины и детализации звучания. Акустическая система с 30-мм мембраной из углеродного волокна передает кристально чистые высокие частоты и упругий естественный бас. Восемь микрофонов и интеллектуальный процессор Integrated V1 отсекают высоко- и среднечастотные шумы города и транспорта. Наушники поддерживают передачу несжатого Hi-Res звука по Bluetooth с кодеком LDAC и одновременное подключение к двум устройствам (Multipoint).",
                Price = 29990m,
                StockQuantity = 1,
                ImageUrl = "/images/products/sony-wh-1000xm5.png",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Тип конструкции"] = "Полноразмерные беспроводные, закрытое акустическое оформление",
                    ["Драйверы"] = "30 мм карбоновый композитный диффузор с неодимовым магнитом",
                    ["Шумоподавление"] = "Активное адаптивное ANC (процессоры HD QN1 + V1, 8 микрофонов)",
                    ["Кодеки"] = "LDAC, AAC, SBC, поддержка Hi-Res Audio Wireless и DSEE Extreme",
                    ["Подключение"] = "Bluetooth 5.2 (Multipoint на 2 устройства), USB-C для зарядки, аудиокабель 3.5 мм",
                    ["Автономность"] = "До 30 часов (с ANC) / до 40 часов (без ANC), быстрая зарядка 3 мин = 3 часа работы"
                }
            },
            new Product
            {
                Id = 4,
                Name = "Apple Watch Ultra 2 Satin Black 49mm Titanium GPS+Cellular",
                Category = "Умный дом и часы",
                Brand = "Apple",
                ProductType = ProductTypes.Smartwatches,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["OLED", "Титан", "Влагозащита", "GPS"],
                ShortDescription = "Корпус из черного титана Grade 5 с сапфировым стеклом, дисплей 3000 нит, двухчастотный GPS L1/L5 и датчик апноэ сна.",
                FullDescription = "Apple Watch Ultra 2 в глубоком исполнении Satin Black Titanium — эталонные смарт-часы для экстремальных нагрузок, марафонов и глубоководных погружений. Корпус из матового титана 49 мм с алмазоподобным углеродным покрытием DLC защищает сапфировое стекло от царапин. Дисплей Retina выдает яркость до 3000 нит, обеспечивая безупречную читаемость под прямым солнцем. Двухчастотный GPS L1/L5 гарантирует точнейший трекинг, глубиномер сертифицирован по стандарту EN13319 до 40 метров, а улучшенные датчики отслеживают признаки апноэ сна.",
                Price = 74990m,
                StockQuantity = 0,
                ImageUrl = "/images/products/apple-watch-ultra-2.jpg",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Корпус и стекло"] = "Черный титан Grade 5 49 мм (Satin Black DLC), плоское сапфировое стекло",
                    ["Экран"] = "1.92\" Always-On Retina LTPO OLED, пиковая яркость 3000 нит, ночной режим",
                    ["Датчики здоровья"] = "ЭКГ, пульсоксиметр SpO2, температура тела и воды, глубиномер, детектор апноэ сна",
                    ["Влагозащита"] = "100 м (WR100), сертификация для дайвинга EN13319 (до 40 м), MIL-STD 810H",
                    ["Навигация и связь"] = "Двухчастотный GPS L1+L5, ГЛОНАСС, Galileo, LTE/eSIM, звонки, сирена 86 дБ",
                    ["Автономность"] = "До 36 часов в стандартном режиме, до 72 часов в Low Power Mode"
                }
            },
            new Product
            {
                Id = 5,
                Name = "Apple iPad Pro 13\" M4 256GB Wi-Fi Space Black",
                Category = "Смартфоны и гаджеты",
                Brand = "Apple",
                ProductType = ProductTypes.Tablets,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["OLED", "120+ Гц", "AI", "USB-C"],
                ShortDescription = "Двухслойный Ultra Retina XDR Tandem OLED экран 120 Гц, чип нового поколения Apple M4 и рекордная толщина корпуса 5.1 мм.",
                FullDescription = "Новый iPad Pro 13 дюймов на базе чипа Apple M4 — революция среди планшетов для профессионалов. Инновационный дисплей Tandem OLED объединяет два слоя органических светодиодов для достижения яркости 1000 нит по всей площади и 1600 нит в пике HDR. Процессор M4 оснащен аппаратным ускорением трассировки лучей и производительным 16-ядерным блоком Neural Engine. Корпус толщиной всего 5.1 мм делает этот планшет самым тонким продуктом в истории Apple.",
                Price = 119990m,
                StockQuantity = 6,
                ImageUrl = "/images/products/ipad-pro-13-m4.jpg",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Экран"] = "13\" Ultra Retina XDR Tandem OLED (2752x2064) 120Hz ProMotion, до 1600 нит HDR",
                    ["Процессор"] = "Apple M4 (9 ядер CPU, 10 ядер GPU с трассировкой лучей, 16-core Neural Engine)",
                    ["Память"] = "8 GB ОЗУ / 256 GB NVMe SSD",
                    ["Толщина и вес"] = "5.1 мм, вес 579 г, алюминиевый корпус",
                    ["Интерфейсы"] = "Thunderbolt / USB 4 (до 40 Гбит/с), Wi-Fi 6E, Face ID, поддержка Apple Pencil Pro",
                    ["Аккумулятор"] = "38.99 Вт·ч, до 10 часов веб-серфинга и видео"
                }
            },
            new Product
            {
                Id = 6,
                Name = "Кастомная клавиатура Keychron Q1 Max Wireless 2.4G/BT Hot-Swap Red",
                Category = "Аксессуары и периферия",
                Brand = "Keychron",
                ProductType = ProductTypes.Keyboards,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["USB-C", "Bluetooth", "Игровой"],
                ShortDescription = "Тройное подключение 2.4G / Bluetooth / Type-C 1000 Гц, цельный алюминиевый корпус 6063, 5 слоев шумоизоляции и свитчи Gateron Jupiter.",
                FullDescription = "Keychron Q1 Max — вершина премиальной линейки механических клавиатур Keychron. Обновленная модель Max получила сверхбыстрое беспроводное подключение по радиоканалу 2.4 ГГц с частотой опроса 1000 Гц наряду с Bluetooth 5.1. Внутри тяжелого фрезерованного алюминиевого корпуса установлена обновленная 5-слойная акустическая система из пены IXPE, латекса и Poron, делающая звук переключателей благородно глубоким и «мраморным». Премиальные смазанные свитчи Gateron Jupiter Red обеспечивают мягкий ход, а поддержка QMK/VIA открывает безграничные возможности переназначения клавиш и макросов.",
                Price = 21990m,
                StockQuantity = 11,
                ImageUrl = "/images/products/keychron-q1-max.jpg",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Корпус"] = "Цельный анодированный алюминий CNC 6063, вес 1.73 кг, двойной демпфер Double-Gasket",
                    ["Подключение"] = "2.4 ГГц (1000 Гц опрос) + Bluetooth 5.1 (на 3 устройства) + Type-C",
                    ["Шумоизоляция"] = "5 акустических слоев: демпфер Poron, вспененный IXPE, акустическая пленка PET и латекс",
                    ["Переключатели"] = "Gateron Jupiter Red (линейные, заводская смазка), горячая замена Hot-Swap",
                    ["Кейкапы"] = "Double-Shot PBT сферического профиля KSA (толщина 1.5 мм, не стираются)",
                    ["Прошивка"] = "Полная совместимость с QMK / VIA для macOS, Windows и Linux"
                }
            },
            new Product
            {
                Id = 7,
                Name = "Акустическая система Marshall Stanmore III Bluetooth Black",
                Category = "Аудио и наушники",
                Brand = "Marshall",
                ProductType = ProductTypes.Speakers,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["Bluetooth", "Hi-Res"],
                ShortDescription = "Культовый ретро-дизайн, общая мощность 80 Вт RMS, широкая стереопанорама, Bluetooth 5.2 и аналоговое управление.",
                FullDescription = "Marshall Stanmore III — мощная акустическая система средней величины, предназначенная для любого жилого пространства. Новое поколение получило твитеры, направленные под углом наружу, и обновленные волноводы для создания широкой и равномерной звуковой сцены. Функция Dynamic Loudness корректирует тональный баланс на любой громкости. Корпус обтянут экокожей с культовой латунной панелью регуляторов низких и высоких частот.",
                Price = 36990m,
                StockQuantity = 5,
                ImageUrl = "/images/products/marshall-stanmore-3.jpg",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Мощность"] = "80 Вт RMS (50 Вт вуфер класс D + 2x 15 Вт твитеры класс D)",
                    ["Частотный диапазон"] = "45 – 20 000 Гц, звуковое давление до 97 дБ",
                    ["Интерфейсы"] = "Bluetooth 5.2 (LE Audio ready), AUX 3.5 мм, RCA вход",
                    ["Управление"] = "Латунные аналоговые регуляторы Volume, Bass, Treble",
                    ["Питание"] = "Сеть 100–240 В, 50/60 Гц"
                }
            },
            new Product
            {
                Id = 8,
                Name = "Яндекс Станция Дуо Макс с Алисой и экраном 10.5\"",
                Category = "Умный дом и часы",
                Brand = "Яндекс",
                ProductType = ProductTypes.SmartHome,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["AI", "Zigbee", "Bluetooth"],
                ShortDescription = "Сенсорный поворотный 10.5\" Full HD экран, встроенный хаб Zigbee 3.0, камера 13 Мп со шторкой и мощный звук 60 Вт с сабвуфером.",
                FullDescription = "Яндекс Станция Дуо Макс — флагманский центр умного дома с искусственным интеллектом YandexGPT. Моторизованный экран автоматически меняет ориентацию с книжной на альбомную для удобного просмотра фильмов, рецептов и виджетов погоды. Встроенный модуль Zigbee 3.0 позволяет связывать умные датчики, реле и освещение локально, даже без подключения к интернету. Акустическая система мощностью 60 Вт с отдельным сабвуфером и пассивными излучателями выдает сочный, детальный звук.",
                Price = 34990m,
                StockQuantity = 2,
                ImageUrl = "/images/products/yandex-station-duo-max.jpg",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Назначение"] = "Умная колонка с поворотным 10.5\" Full HD (1920x1200) экраном и хабом умного дома",
                    ["Мощность / Звук"] = "60 Вт RMS: 2 широкополосных динамика, сабвуфер, пассивные радиаторы",
                    ["Связь и протоколы"] = "Встроенный хаб Zigbee 3.0, Matter over Wi-Fi, Wi-Fi 6, Bluetooth 5.2",
                    ["Функции ИИ"] = "Алиса на базе нейросети YandexGPT, массив из 8 микрофонов, автокадрирование камеры 13 Мп",
                    ["Особенности"] = "Моторизованный поворот экрана, механическая шторка камеры"
                }
            },
            new Product
            {
                Id = 9,
                Name = "Samsung Galaxy S24 Ultra 12/512GB Titanium Gray",
                Category = "Смартфоны и гаджеты",
                Brand = "Samsung",
                ProductType = ProductTypes.Smartphones,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["OLED", "120+ Гц", "Титан", "5G", "AI", "USB-C", "Влагозащита", "S-Pen"],
                ShortDescription = "Процессор Snapdragon 8 Gen 3 for Galaxy, 12 ГБ ОЗУ, антибликовый экран 6.8\" Dynamic AMOLED 2X, встроенный стилус S-Pen и функции Galaxy AI.",
                FullDescription = "Samsung Galaxy S24 Ultra — бескомпромиссный флагман в прочном титановом корпусе Titanium Gray. Оснащен кастомным чипсетом Snapdragon 8 Gen 3 for Galaxy и глубоко интегрированным искусственным интеллектом Galaxy AI: от синхронного перевода звонков Live Translate до функции Circle to Search. Основная камера 200 Мп дополнена 50 Мп перископом с 5-кратным оптическим зумом. Плоский экран защищен революционным антибликовым стеклом Corning Gorilla Armor.",
                Price = 84990m,
                StockQuantity = 7,
                ImageUrl = "/images/products/galaxy-s24-ultra.jpg",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Экран"] = "6.8\" Dynamic AMOLED 2X (3120x1440) 1-120Hz LTPO, стекло Gorilla Armor, до 2600 нит",
                    ["Процессор"] = "Qualcomm Snapdragon 8 Gen 3 for Galaxy (4 нм, до 3.39 ГГц, NPU Hexagon)",
                    ["Память"] = "12 GB LPDDR5X / 512 GB UFS 4.0",
                    ["Камеры"] = "200 MP (OIS, f/1.7) + 50 MP (5x перископ OIS) + 12 MP Ultra-Wide + 10 MP (3x OIS)",
                    ["Корпус и защита"] = "Титановый сплав Grade 5 (Titanium Gray), пылевлагозащита IP68, стилус S-Pen в корпусе",
                    ["Аккумулятор и зарядка"] = "5000 мА·ч, быстрая зарядка 45W USB-C, беспроводная зарядка 15W",
                    ["Связь и ИИ"] = "5G, Wi-Fi 7, Bluetooth 5.3, NFC, Galaxy AI (Live Translate, Circle to Search)"
                }
            },
            new Product
            {
                Id = 10,
                Name = "Apple MacBook Pro 16\" M4 Max 36GB / 1TB SSD Space Black",
                Category = "Ноутбуки и ПК",
                Brand = "Apple",
                ProductType = ProductTypes.Laptops,
                ReleaseYear = 2025,
                WarrantyMonths = 12,
                Tags = ["120+ Гц", "AI", "USB-C"],
                ShortDescription = "16 ядер CPU, 40 ядер GPU, аппаратный рейтрейсинг 2-го поколения, 3 порта Thunderbolt 5 (120 Гбит/с), нанотекстурный экран Liquid Retina XDR и до 24 ч работы.",
                FullDescription = "Флагманский MacBook Pro 16 на процессоре Apple M4 Max создан для самых требовательных профессионалов: специалистов по машинному обучению, 3D-аниматоров и видеографов. Чипсет M4 Max оснащен 16-ядерным центральным процессором и 40-ядерным графическим процессором с поддержкой аппаратной трассировки лучей и сеточных шейдеров. Три порта Thunderbolt 5 обеспечивают молниеносную пропускную способность до 120 Гбит/с для подключения накопителей и нескольких 8K-мониторов. Дисплей Liquid Retina XDR с нанотекстурным антибликовым покрытием выдает до 1600 нит пиковой яркости в HDR и до 1000 нит при солнечном свете.",
                Price = 349990m,
                StockQuantity = 4,
                ImageUrl = "/images/products/macbook-pro-16-space-black.jpg",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Экран"] = "16.2\" Liquid Retina XDR (3456x2234) ProMotion 120Hz, нанотекстурное стекло, 1600 нит пик HDR",
                    ["Процессор"] = "Apple M4 Max (16 ядер CPU: 12 производительных + 4 энергоэффективных, 16-core Neural Engine)",
                    ["Видеокарта"] = "40-ядерный интегрированный GPU Apple M4 Max с аппаратным рейтрейсингом 2-го поколения",
                    ["Память"] = "36 GB объединенной памяти (410 ГБ/с) / 1 TB NVMe SSD",
                    ["Вес и габариты"] = "2.16 кг, толщина 1.68 см, цельный алюминиевый корпус Space Black",
                    ["Интерфейсы"] = "3x Thunderbolt 5 (до 120 Гбит/с), HDMI 2.1 (8K 60Hz), SDXC слот, MagSafe 3 140W, Wi-Fi 6E",
                    ["Автономность"] = "До 24 часов автономной работы от аккумулятора 100 Вт·ч, быстрая зарядка 50% за 30 мин"
                }
            },
            new Product
            {
                Id = 11,
                Name = "Беспроводные наушники Apple AirPods Max USB-C Space Gray",
                Category = "Аудио и наушники",
                Brand = "Apple",
                ProductType = ProductTypes.Headphones,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["ANC", "Hi-Res", "USB-C", "Bluetooth"],
                ShortDescription = "Индивидуальный динамический драйвер 40 мм, вычислительное аудио с чипами Apple H1, активный шумодав и порт Type-C.",
                FullDescription = "AirPods Max гармонично сочетают аудиофильское звучание и передовые цифровые технологии Apple. Дышащее сетчатое оголовье снижает давление на голову, а чашки из анодированного алюминия соединены шарнирным механизмом для идеального прилегания. Наушники оснащены обновленным разъемом USB-C для универсальной зарядки и поддержки проводного аудио высокого разрешения Lossless.",
                Price = 54990m,
                StockQuantity = 5,
                ImageUrl = "/images/products/airpods-max-midnight.jpg",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Тип конструкции"] = "Полноразмерные наушники с алюминиевыми чашками, закрытое оформление",
                    ["Драйверы"] = "40 мм динамический драйвер Apple с кольцевыми неодимовыми магнитами",
                    ["Шумоподавление"] = "Активное шумоподавление ANC и адаптивный режим прозрачности (2x чипа Apple H1)",
                    ["Кодеки"] = "AAC, SBC, Lossless Audio через кабель USB-C, Spatial Audio с отслеживанием головы",
                    ["Подключение"] = "Bluetooth 5.0 (экосистема Apple), USB-C (зарядка и проводное аудио)",
                    ["Автономность"] = "До 20 часов воспроизведения с включенным ANC или режимом прозрачности"
                }
            },
            new Product
            {
                Id = 12,
                Name = "Garmin Fenix 8 AMOLED 51mm Sapphire Titanium Slate Gray",
                Category = "Умный дом и часы",
                Brand = "Garmin",
                ProductType = ProductTypes.Smartwatches,
                ReleaseYear = 2025,
                WarrantyMonths = 24,
                Tags = ["OLED", "Титан", "Влагозащита", "GPS"],
                ShortDescription = "Яркий AMOLED-экран 1.4\" под сапфировым стеклом, титановый безель, микрофон и динамик для звонков, сертификация для дайвинга 40 м и до 29 дней работы.",
                FullDescription = "Garmin Fenix 8 AMOLED 51mm — вершина мультиспортивных премиальных смарт-часов нового поколения. Оснащен сочным 1.4-дюймовым AMOLED-дисплеем с защитой сапфировым стеклом и безелем из титана с DLC-покрытием. Главные новшества: герметичные сенсорные индуктивные кнопки с сертификацией для дайвинга на глубину до 40 метров, а также встроенные влагозащищенные микрофон и динамик для совершения звонков и управления голосовыми командами без телефона. Многодиапазонный GPS с технологией SatIQ гарантирует непревзойденную точность трека при автономности до 29 дней.",
                Price = 104990m,
                StockQuantity = 3,
                ImageUrl = "/images/products/garmin-fenix-8.jpg",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Корпус и стекло"] = "Титан с DLC-покрытием 51 мм, сапфировое стекло Sapphire Crystal, индуктивные кнопки",
                    ["Экран"] = "1.4\" цветной AMOLED (454x454) с функцией Always-On Display",
                    ["Датчики здоровья"] = "Оптический пульсометр Elevate Gen 5 с ЭКГ, SpO2, глубиномер, барометр, компас",
                    ["Влагозащита"] = "100 м (10 ATM), сертификация для подводного плавания EN13319 (до 40 м)",
                    ["Навигация и связь"] = "Многодиапазонный GNSS (GPS/ГЛОНАСС/Galileo) SatIQ, микрофон и динамик, LED-фонарик",
                    ["Автономность"] = "До 29 дней в режиме смарт-часов, до 84 часов в непрерывном режиме GPS"
                }
            },
            new Product
            {
                Id = 13,
                Name = "Google Pixel 9 Pro XL 16/256GB Obsidian Black",
                Category = "Смартфоны и гаджеты",
                Brand = "Google",
                ProductType = ProductTypes.Smartphones,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["OLED", "120+ Гц", "5G", "AI", "USB-C", "Влагозащита"],
                ShortDescription = "Чипсет Google Tensor G4, 16 ГБ ОЗУ, яркий дисплей Super Actua 120 Гц до 3000 нит, автономный Gemini Nano и 7 лет обновлений.",
                FullDescription = "Google Pixel 9 Pro XL — флагман линейки Pixel в цвете Obsidian. Оснащен кастомным чипсетом Google Tensor G4 и 16 ГБ оперативной памяти для безупречной работы новейших нейросетей Gemini. Тройная камера профессионального уровня: 50 Мп основной модуль, 48 Мп сверхширокоугольный с макрофокусом и 48 Мп телеобъектив с 5-кратным оптическим зумом (до 30x Super Res Zoom). Экран защищен стеклом Gorilla Glass Victus 2, а корпус выполнен из премиального матового стекла с глянцевой полированной металлической рамкой.",
                Price = 74990m,
                StockQuantity = 6,
                ImageUrl = "/images/products/pixel-9-pro-xl.jpg",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Экран"] = "6.8\" Super Actua LTPO OLED (2992x1344) 1-120Hz, яркость до 3000 нит, Gorilla Glass Victus 2",
                    ["Процессор"] = "Google Tensor G4 (4 нм, копроцессор безопасности Titan M2)",
                    ["Память"] = "16 GB LPDDR5X / 256 GB UFS 3.1",
                    ["Камеры"] = "50 MP Octa PD (f/1.68, OIS) + 48 MP Ultra-Wide (макро) + 48 MP 5x Telephoto (Super Res Zoom 30x)",
                    ["Корпус и защита"] = "Полированный алюминий, матовое стекло Gorilla Glass Victus 2, защита IP68",
                    ["Аккумулятор и зарядка"] = "5060 мА·ч, быстрая зарядка 37W USB-C, беспроводная зарядка 23W",
                    ["Связь и ИИ"] = "5G, Wi-Fi 7, Bluetooth 5.3, NFC, Gemini Nano, 7 лет обновлений Android"
                }
            },
            new Product
            {
                Id = 14,
                Name = "Робот-пылесос Roborock S8 MaxV Ultra со станцией RockDock Ultra 8-в-1",
                Category = "Умный дом и часы",
                Brand = "Roborock",
                ProductType = ProductTypes.SmartHome,
                ReleaseYear = 2025,
                WarrantyMonths = 24,
                Tags = ["AI", "LiDAR", "Автономный"],
                ShortDescription = "Всасывание 10 000 Па, выдвижная боковая щетка FlexiArm для уборки вплотную к углам, стирка салфетки горячей водой 60°C и видеокамера с ИИ.",
                FullDescription = "Roborock S8 MaxV Ultra — флагман автоматизированной уборки дома. Оснащен мощнейшим мотором HyperForce с силой всасывания 10 000 Па и фирменной роботизированной рукой FlexiArm Design: боковая щетка механически выдвигается в углах и вдоль плинтусов, обеспечивая 100% покрытие площади. Станция RockDock Ultra выполняет полный цикл самообслуживания: опустошает пылесборник, моет швабру горячей водой при температуре 60°C для растворения жира, сушит теплым воздухом и дозирует моющее средство. Встроенный интеллектуальный видеомодуль Reactive AI 2.0 распознает 73 типа мелких препятствий и поддерживает видеозвонки питомцам, а голосовой помощник «Hello Rocky» работает без интернета.",
                Price = 99990m,
                StockQuantity = 2,
                ImageUrl = "/images/products/roborock-s8-maxv.png",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Назначение"] = "Робот-пылесос для сухой и влажной уборки со станцией самообслуживания RockDock Ultra 8-в-1",
                    ["Мощность / Звук"] = "Сила всасывания 10 000 Па HyperForce, двойные силиконовые турбовалики DuoRoller Riser",
                    ["Связь и протоколы"] = "Wi-Fi 2.4/5 ГГц, Matter, приложение Roborock, видеозвонки",
                    ["Функции ИИ"] = "Камера Reactive AI 2.0 (73 типа объектов), голосовой ассистент «Hello Rocky», LiDAR",
                    ["Особенности"] = "Выдвижная боковая щетка FlexiArm, VibraRise 3.0 (подъем 20 мм), мойка швабры водой 60°C"
                }
            },
            new Product
            {
                Id = 15,
                Name = "Беспроводная эргономичная мышь Logitech MX Master 3S Graphite",
                Category = "Аксессуары и периферия",
                Brand = "Logitech",
                ProductType = ProductTypes.Mice,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["USB-C", "Bluetooth"],
                ShortDescription = "Бесшумные переключатели Quiet Clicks, электромагнитное колесо MagSpeed 1000 строк/сек, сенсор Darkfield 8000 DPI на стекле.",
                FullDescription = "Logitech MX Master 3S — идеальный рабочий манипулятор для инженеров, дизайнеров и программистов. Анатомическая форма мыши идеально повторяет изгиб ладони, снимая мышечное напряжение при многочасовой работе. Электромагнитное металлическое колесо MagSpeed позволяет мгновенно прокручивать до 1000 строк в секунду в свободном режиме либо построчно в пошаговом. Датчик 8000 DPI работает на любых поверхностях, включая зеркала и прозрачное стекло.",
                Price = 9990m,
                StockQuantity = 14,
                ImageUrl = "/images/products/logitech-mx-master-3s.png",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Сенсор"] = "Оптический Darkfield с точностью от 200 до 8000 DPI (работает на стекле от 4 мм)",
                    ["Колесико"] = "MagSpeed с автоматическим переключением свободного и храпового хода + боковое колесо",
                    ["Переключатели"] = "Quiet Clicks (на 90% тише предшественников с мягким тактильным щелчком)",
                    ["Подключение"] = "Bluetooth Low Energy + радиоканал Logi Bolt (память на 3 ПК с переключением Easy-Switch)",
                    ["Автономность"] = "До 70 дней работы от встроенного аккумулятора, быстрая зарядка USB-C"
                }
            },
            new Product
            {
                Id = 16,
                Name = "Портативная игровая консоль Valve Steam Deck OLED 1TB",
                Category = "Аксессуары и периферия",
                Brand = "Valve",
                ProductType = ProductTypes.Consoles,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["OLED", "Игровой", "USB-C"],
                ShortDescription = "Дисплей 7.4\" HDR OLED 90 Гц с травленым антибликовым стеклом, 6-нм гибридный процессор AMD, Wi-Fi 6E и батарея 50 Вт·ч.",
                FullDescription = "Steam Deck OLED открывает новый уровень портативного гейминга с потрясающим 7.4-дюймовым OLED-экраном с поддержкой HDR и частотой обновления 90 Гц. Благодаря 6-нм техпроцессу гибридного чипа AMD консоль потребляет меньше энергии и работает до 50% дольше оригинальной версии, оставаясь тихой и прохладной. Встроенный терабайтный NVMe-накопитель и модуль Wi-Fi 6E обеспечивают мгновенную загрузку игр из вашей библиотеки Steam.",
                Price = 64990m,
                StockQuantity = 5,
                ImageUrl = "/images/products/steam-deck-oled.jpg",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Экран"] = "7.4\" HDR OLED (1280x800) 90Hz 1000 нит HDR, премиальное травленое стекло",
                    ["Процессор"] = "6-нм AMD APU (4 ядра Zen 2 до 3.5 ГГц + 8 графических ядер RDNA 2)",
                    ["Память"] = "16 GB LPDDR5-6400 / 1 TB высокоскоростной NVMe SSD + слот microSD",
                    ["Беспроводная связь"] = "Wi-Fi 6E (трехдиапазонный 2.4/5/6 ГГц) + Bluetooth 5.3",
                    ["Автономность"] = "Батарея 50 Вт·ч (от 3 до 12 часов игры), адаптер питания Type-C 45W"
                }
            },
            new Product
            {
                Id = 17,
                Name = "Samsung Galaxy Z Fold 6 12/512GB Silver Shadow",
                Category = "Смартфоны и гаджеты",
                Brand = "Samsung",
                ProductType = ProductTypes.Smartphones,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["OLED", "120+ Гц", "5G", "AI", "USB-C", "Влагозащита", "S-Pen"],
                ShortDescription = "Складной внутренний экран Dynamic AMOLED 2X 7.6\" 120 Гц, сверхпрочный шарнир Dual Rail, Snapdragon 8 Gen 3 for Galaxy и Galaxy AI.",
                FullDescription = "Флагманский складной смартфон с улучшенной симметричной геометрией корпуса и сниженным до 239 граммов весом. Внутренний гибкий дисплей 7.6 дюйма с пиковой яркостью 2600 нит превращает смартфон в компактный планшет для многозадачной работы с тремя приложениями одновременно. Внешний 6.3-дюймовый экран удобен для повседневного использования одной рукой. Полная интеграция функций искусственного интеллекта Galaxy AI для автоперевода диалогов в режиме двойного экрана и работы со стилусом S-Pen Fold Edition.",
                Price = 109990m,
                StockQuantity = 4,
                ImageUrl = "/images/products/galaxy-z-fold-6.jpg",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Экран"] = "Внутренний 7.6\" Dynamic AMOLED 2X (2160x1856) + внешний 6.3\" AMOLED 1-120Hz LTPO, 2600 нит",
                    ["Процессор"] = "Qualcomm Snapdragon 8 Gen 3 for Galaxy (4 нм, до 3.39 ГГц)",
                    ["Память"] = "12 GB LPDDR5X / 512 GB UFS 4.0",
                    ["Камеры"] = "50 MP (OIS) + 10 MP (3x Telephoto OIS) + 12 MP Ultra-Wide",
                    ["Корпус и защита"] = "Усиленный алюминий Armor Aluminum, шарнир Dual Rail, защита IP48, вес 239 г",
                    ["Аккумулятор и зарядка"] = "4400 мА·ч, быстрая зарядка 25W USB-C, беспроводная зарядка 15W",
                    ["Связь и ИИ"] = "5G, Wi-Fi 6E, Bluetooth 5.3, NFC, Galaxy AI, поддержка S-Pen Fold Edition"
                }
            },
            new Product
            {
                Id = 18,
                Name = "Apple iPhone 16 128GB Ultramarine",
                Category = "Смартфоны и гаджеты",
                Brand = "Apple",
                ProductType = ProductTypes.Smartphones,
                ReleaseYear = 2024,
                WarrantyMonths = 12,
                Tags = ["OLED", "5G", "AI", "USB-C", "Влагозащита"],
                ShortDescription = "Дисплей Super Retina XDR 6.1\", процессор A18, сенсорная кнопка Camera Control, двойная камера Fusion 48 Мп и яркий цвет Ultramarine.",
                FullDescription = "Apple iPhone 16 в насыщенном ультрамариновом цвете Ultramarine. Оснащен быстрым 3-нм процессором Apple A18, разработанным специально для работы с Apple Intelligence. Новая кнопка Camera Control дает мгновенный доступ к фото- и видеосъемке. Двойная 48 Мп камера Fusion позволяет делать снимки ультравысокого разрешения и снимать пространственные фото и видео (Spatial Video). Корпус выполнен из аэрокосмического алюминия и окрашенного в массе стекла с улучшенным Ceramic Shield.",
                Price = 64990m,
                StockQuantity = 9,
                ImageUrl = "/images/products/iphone-16-ultramarine.jpg",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Экран"] = "6.1\" Super Retina XDR OLED (2556x1179) 60Hz, Ceramic Shield, яркость до 2000 нит",
                    ["Процессор"] = "Apple A18 (3 нм TSMC, 6 ядер CPU, 5 ядер GPU, 16-core Neural Engine)",
                    ["Память"] = "8 GB LPDDR5X / 128 GB NVMe",
                    ["Камеры"] = "48 MP Fusion (f/1.6, OIS Sensor-Shift, 2x опт. зум) + 12 MP Ultra-Wide с макро",
                    ["Корпус и защита"] = "Аэрокосмический алюминий, матовое стекло, пылевлагозащита IP68",
                    ["Аккумулятор и зарядка"] = "3561 мА·ч (до 22 ч видео), быстрая зарядка MagSafe 25W, порт USB-C",
                    ["Связь и ИИ"] = "5G, Wi-Fi 7, Bluetooth 5.3, NFC, Apple Intelligence"
                }
            },
            new Product
            {
                Id = 19,
                Name = "Apple iPhone 18 Pro Max 512GB Desert Titanium",
                Category = "Смартфоны и гаджеты",
                Brand = "Apple",
                ProductType = ProductTypes.Smartphones,
                ReleaseYear = 2026,
                WarrantyMonths = 24,
                Tags = ["OLED", "120+ Гц", "Титан", "5G", "AI", "USB-C", "Влагозащита"],
                ShortDescription = "Новейший 2-нм чип Apple A20 Pro, 12 ГБ ОЗУ, перископический зум 8x, дисплей 6.9\" ProMotion 120 Гц и расширенный Apple Intelligence 2.0.",
                FullDescription = "Флагман нового поколения Apple iPhone 18 Pro Max на революционном 2-нм процессоре A20 Pro. Увеличенная до 12 ГБ оперативная память обеспечивает мгновенную локальную работу мультимодального ИИ Apple Intelligence 2.0. Обновленный блок камер оснащен тройной матрицей по 48 Мп с оптическим телеобъективом нового поколения и улучшенной ночной стабилизацией Sensor-Shift 3.",
                Price = 184990m,
                StockQuantity = 5,
                ImageUrl = "/images/products/iphone-18-pro-max.jpg",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Экран"] = "6.9\" Super Retina XDR OLED (2868x1320), 1-120Hz ProMotion LTPO, антиблик, до 2600 нит",
                    ["Процессор"] = "Apple A20 Pro (2 нм TSMC, 6 ядер CPU, 6 ядер GPU, 32-core Neural Engine)",
                    ["Память"] = "12 GB LPDDR5X / 512 GB NVMe",
                    ["Камеры"] = "48 MP Fusion + 48 MP Ultra-Wide + 48 MP Перископ 8x (OIS Sensor-Shift 3)",
                    ["Корпус и защита"] = "Титан Grade 5, Ceramic Shield нового поколения, пылевлагозащита IP68",
                    ["Аккумулятор и зарядка"] = "5100 мА·ч (до 38 ч видео), MagSafe 30W, USB-C 3.2",
                    ["Связь и ИИ"] = "5G Advanced, Wi-Fi 7, Bluetooth 5.4, NFC, Apple Intelligence 2.0"
                }
            },
            new Product
            {
                Id = 20,
                Name = "Apple iPhone 18 Pro 256GB Natural Titanium",
                Category = "Смартфоны и гаджеты",
                Brand = "Apple",
                ProductType = ProductTypes.Smartphones,
                ReleaseYear = 2026,
                WarrantyMonths = 24,
                Tags = ["OLED", "120+ Гц", "Титан", "5G", "AI", "USB-C", "Влагозащита"],
                ShortDescription = "Компактный Pro-флагман 6.3\" с 2-нм чипом Apple A20 Pro, 12 ГБ ОЗУ, тройной камерой 48 Мп и титановым корпусом.",
                FullDescription = "Apple iPhone 18 Pro объединяет максимальную производительность чипа A20 Pro и удобную эргономику 6.3-дюймового дисплея Super Retina XDR ProMotion 120 Гц. Тонкие рамки, обновленная система охлаждения с испарительной камерой и тройная система камер 48 Мп делают его идеальным инструментом для фотографов и мобильных разработчиков.",
                Price = 144990m,
                StockQuantity = 7,
                ImageUrl = "/images/products/iphone-18-pro-natural.jpg",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Экран"] = "6.3\" Super Retina XDR OLED (2622x1206), 1-120Hz ProMotion LTPO, до 2600 нит",
                    ["Процессор"] = "Apple A20 Pro (2 нм TSMC, 6 ядер CPU, 6 ядер GPU, 32-core Neural Engine)",
                    ["Память"] = "12 GB LPDDR5X / 256 GB NVMe",
                    ["Камеры"] = "48 MP Fusion + 48 MP Ultra-Wide + 48 MP 5x Telephoto (OIS)",
                    ["Корпус и защита"] = "Титан Grade 5 (Natural Titanium), Ceramic Shield, IP68",
                    ["Аккумулятор и зарядка"] = "4150 мА·ч (до 30 ч видео), MagSafe 30W, USB-C 3.2",
                    ["Связь и ИИ"] = "5G Advanced, Wi-Fi 7, Bluetooth 5.4, NFC, Apple Intelligence 2.0"
                }
            },
            new Product
            {
                Id = 21,
                Name = "Apple iPhone 18 256GB Space Black",
                Category = "Смартфоны и гаджеты",
                Brand = "Apple",
                ProductType = ProductTypes.Smartphones,
                ReleaseYear = 2026,
                WarrantyMonths = 12,
                Tags = ["OLED", "120+ Гц", "5G", "AI", "USB-C", "Влагозащита"],
                ShortDescription = "Базовый флагман 2026 года наконец с экраном 120 Гц ProMotion, чипом Apple A20 и двойной камерой 48 Мп.",
                FullDescription = "Долгожданное обновление базовой линейки: iPhone 18 получил плавный LTPO OLED экран 6.1\" с частотой обновления 120 Гц, мощный процессор Apple A20 и удвоенный базовый объем памяти 256 ГБ. Отличный баланс цены, автономности и возможностей искусственного интеллекта.",
                Price = 94990m,
                StockQuantity = 6,
                ImageUrl = "/images/products/iphone-18-black.png",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Экран"] = "6.1\" Super Retina XDR OLED (2556x1179), 1-120Hz ProMotion LTPO, до 2200 нит",
                    ["Процессор"] = "Apple A20 (3 нм, 6 ядер CPU, 5 ядер GPU, 16-core Neural Engine)",
                    ["Память"] = "8 GB LPDDR5X / 256 GB NVMe",
                    ["Камеры"] = "48 MP Fusion (OIS) + 12 MP Ultra-Wide с автофокусом",
                    ["Корпус и защита"] = "Аэрокосмический алюминий, матовое стекло, IP68",
                    ["Аккумулятор и зарядка"] = "3850 мА·ч (до 25 ч видео), MagSafe 25W, USB-C",
                    ["Связь и ИИ"] = "5G, Wi-Fi 7, Bluetooth 5.4, NFC, Apple Intelligence 2.0"
                }
            },
            new Product
            {
                Id = 22,
                Name = "Samsung Galaxy S26 Ultra 16/512GB Titanium Black",
                Category = "Смартфоны и гаджеты",
                Brand = "Samsung",
                ProductType = ProductTypes.Smartphones,
                ReleaseYear = 2026,
                WarrantyMonths = 24,
                Tags = ["OLED", "120+ Гц", "Титан", "5G", "AI", "USB-C", "Влагозащита", "S-Pen"],
                ShortDescription = "Процессор Snapdragon 8 Elite Gen 2, 16 ГБ ОЗУ, 200 Мп камера нового поколения, экран 3200 нит с Gorilla Armor 2 и S-Pen.",
                FullDescription = "Samsung Galaxy S26 Ultra устанавливает новую планку Android-флагманов. В основе — новейший Snapdragon 8 Elite Gen 2 с передовым NPU для локального Galaxy AI, 16 ГБ быстрой памяти LPDDR5X и накопитель UFS 4.1. Улучшенный плоский экран 6.9\" Dynamic AMOLED 2X с антибликовым покрытием Gorilla Armor 2 достигает яркости 3200 нит, а кремний-углеродная батарея 5500 мА·ч поддерживает зарядку 65W.",
                Price = 139990m,
                StockQuantity = 6,
                ImageUrl = "/images/products/galaxy-s26-ultra.jpg",
                IsFeatured = true,
                Specifications = new()
                {
                    ["Экран"] = "6.9\" Dynamic AMOLED 2X (3120x1440) 1-120Hz LTPO, Gorilla Armor 2, до 3200 нит",
                    ["Процессор"] = "Qualcomm Snapdragon 8 Elite Gen 2 for Galaxy (3 нм)",
                    ["Память"] = "16 GB LPDDR5X / 512 GB UFS 4.1",
                    ["Камеры"] = "200 MP (f/1.4, OIS) + 50 MP (5x перископ) + 50 MP Ultra-Wide + 12 MP (3x OIS)",
                    ["Корпус и защита"] = "Титан Grade 5 (Titanium Black), защита IP68, стилус S-Pen в корпусе",
                    ["Аккумулятор и зарядка"] = "5500 мА·ч (кремний-углеродный), зарядка 65W USB-C, беспроводная 25W",
                    ["Связь и ИИ"] = "5G, Wi-Fi 7, Bluetooth 5.4, NFC, Galaxy AI 2.0"
                }
            },
            new Product
            {
                Id = 23,
                Name = "Google Pixel 11 Pro XL 16/512GB Obsidian",
                Category = "Смартфоны и гаджеты",
                Brand = "Google",
                ProductType = ProductTypes.Smartphones,
                ReleaseYear = 2026,
                WarrantyMonths = 24,
                Tags = ["OLED", "120+ Гц", "5G", "AI", "USB-C", "Влагозащита"],
                ShortDescription = "Новый TSMC-чип Google Tensor G6 (3 нм), 16 ГБ ОЗУ, экран Super Actua 3200 нит и продвинутая вычислительная фотография Gemini.",
                FullDescription = "Google Pixel 11 Pro XL получил долгожданный процессор Tensor G6, произведенный по 3-нм техпроцессу TSMC, что вывело энергоэффективность и скорость работы на уровень топовых решений. Три камеры с крупными сенсорами и алгоритмами Gemini Video Boost снимают эталонное видео в 8K даже при слабом освещении.",
                Price = 119990m,
                StockQuantity = 5,
                ImageUrl = "/images/products/pixel-11-pro-xl.jpg",
                IsFeatured = false,
                Specifications = new()
                {
                    ["Экран"] = "6.8\" Super Actua LTPO OLED (2992x1344) 1-120Hz, яркость до 3200 нит, Victus 2",
                    ["Процессор"] = "Google Tensor G6 (3 нм TSMC, чип безопасности Titan M3)",
                    ["Память"] = "16 GB LPDDR5X / 512 GB UFS 4.0",
                    ["Камеры"] = "50 MP Octa PD (1\" сенсор, OIS) + 48 MP Ultra-Wide + 48 MP 5x Telephoto",
                    ["Корпус и защита"] = "Аэрокосмический алюминий, матовое стекло Gorilla Glass Victus 2, IP68",
                    ["Аккумулятор и зарядка"] = "5200 мА·ч, быстрая зарядка 45W USB-C, беспроводная Qi2 25W",
                    ["Связь и ИИ"] = "5G, Wi-Fi 7, Bluetooth 5.4, NFC, Gemini Pro On-Device, 7 лет обновлений"
                }
            }
        ]);

        _reviews.AddRange([
            new Review
            {
                Id = "rev-01",
                ProductId = 1,
                UserId = "user-client-01",
                UserName = "Иван Морозов",
                Rating = 5,
                Comment = "Перешел на iPhone 16 Pro Max. Чип A18 Pro — это просто зверь, кнопка Camera Control оказалась очень удобной для съемки на ходу. Камера дает настоящее кинематографическое боке в портретах, а ночные кадры вышли на уровень профессиональных камер.",
                CreatedAt = DateTime.UtcNow.AddDays(-12),
                ModeratorReply = "Иван, благодарим за развернутый отзыв! Очень рады, что линейка 16 Pro Max, процессор A18 Pro и Camera Control оставили столь яркие впечатления. Приятного использования!",
                ModeratorName = "Роман Белов",
                ModeratorReplyAt = DateTime.UtcNow.AddDays(-11)
            },
            new Review
            {
                Id = "rev-02",
                ProductId = 2,
                UserId = "user-client-01",
                UserName = "Иван Морозов",
                Rating = 5,
                Comment = "Брал для видеомонтажа в DaVinci Resolve и 3D-анимации в Blender. OLED-матрица 240 Гц выдает идеальный глубокий черный цвет без ореолов. При тяжелом рендере охлаждение шумит умеренно, троттлинга частот нет. За свою цену со скидкой на остаток склада — шикарный выбор.",
                CreatedAt = DateTime.UtcNow.AddDays(-6),
                ModeratorReply = null
            },
            new Review
            {
                Id = "rev-03",
                ProductId = 3,
                UserId = "user-client-01",
                UserName = "Алексей Соколов",
                Rating = 5,
                Comment = "Шумоподавление в самолете и метро глушит практически весь низкочастотный гул двигателя. Посадка очень мягкая, оголовье не давит на макушку даже после четырех часов работы в опенспейсе. По звуку через кодек LDAC на Android — чистота и отличная сцена.",
                CreatedAt = DateTime.UtcNow.AddDays(-8),
                ModeratorReply = "Алексей, спасибо за доверие! Рады, что акустика Sony помогает сохранять концентрацию в поездках и офисе.",
                ModeratorName = "Роман Белов",
                ModeratorReplyAt = DateTime.UtcNow.AddDays(-7)
            },
            new Review
            {
                Id = "rev-04",
                ProductId = 6,
                UserId = "user-client-01",
                UserName = "Дмитрий Корнеев",
                Rating = 5,
                Comment = "Тяжелый алюминиевый брусок — на столе стоит мертво, ни малейшего скрипа. Смазанные красные свитчи звучат глухо и породисто, без металлического звона пружин. Единственное — корпус высокий, поэтому для комфортной печати советую сразу брать подставку под запястья.",
                CreatedAt = DateTime.UtcNow.AddDays(-4),
                ModeratorReply = "Дмитрий, благодарим за экспертную оценку! Действительно, для массивных механических клавиатур деревянная или гелевая подставка обеспечивает идеальный угол кисти.",
                ModeratorName = "Роман Белов",
                ModeratorReplyAt = DateTime.UtcNow.AddDays(-3)
            },
            new Review
            {
                Id = "rev-05",
                ProductId = 9,
                UserId = "user-client-01",
                UserName = "Сергей Васильев",
                Rating = 5,
                Comment = "Перешел на Galaxy S24 Ultra — процессор Snapdragon 8 Gen 3 for Galaxy творит чудеса! Ни малейшего нагрева в любых задачах, автономность бьет рекорды. Стекло Gorilla Armor полностью убирает блики на ярком солнце, а сенсор 200 Мп и обновленный перископ делают шикарные детализированные снимки.",
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                ModeratorReply = "Сергей, спасибо за детальный отзыв! Скорость Snapdragon 8 Gen 3, Galaxy AI и дисплей со стеклом Gorilla Armor действительно делают линейку S24 Ultra настоящим шедевром.",
                ModeratorName = "Роман Белов",
                ModeratorReplyAt = DateTime.UtcNow.AddDays(-1)
            }
        ]);

        var demoOrder = new Order
        {
            Id = "ord-demo-01",
            OrderNumber = "ORD-2026-1001",
            UserId = "user-client-01",
            CustomerName = "Иван Морозов",
            CustomerPhone = "+7 (999) 123-45-67",
            ShippingAddress = "г. Москва, ул. Арбат, д. 24, кв. 10",
            DeliveryMethod = DeliveryMethods.Courier,
            PaymentMethod = "Картой онлайн",
            Comment = "Позвонить за 40 минут до доставки, домофон код #24",
            Status = OrderStatus.Processing,
            SubtotalAmount = 124980m,
            DiscountAmount = 0m,
            ShippingCost = 0m,
            TotalAmount = 124980m,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            StatusHistory = new()
            {
                new OrderStatusHistoryItem { Status = OrderStatus.New, Note = "Заказ оформлен на сайте", ChangedAt = DateTime.UtcNow.AddDays(-1) },
                new OrderStatusHistoryItem { Status = OrderStatus.Paid, Note = "Оплата подтверждена (Картой онлайн)", ChangedAt = DateTime.UtcNow.AddDays(-1).AddMinutes(4) },
                new OrderStatusHistoryItem { Status = OrderStatus.Processing, Note = "Передан на сборку и комплектацию", ChangedAt = DateTime.UtcNow.AddHours(-18) }
            },
            Items = new()
            {
                new OrderItem
                {
                    ProductId = 1,
                    ProductName = "Apple iPhone 16 Pro Max 256GB Natural Titanium",
                    ProductImage = "/images/products/iphone-16-pro-natural.jpg",
                    UnitPrice = 114990m,
                    Quantity = 1
                },
                new OrderItem
                {
                    ProductId = 15,
                    ProductName = "Беспроводная эргономичная мышь Logitech MX Master 3S Graphite",
                    ProductImage = "/images/products/logitech-mx-master-3s.png",
                    UnitPrice = 9990m,
                    Quantity = 1
                }
            }
        };

        var histOrders = new List<Order>
        {
            demoOrder,
            new Order
            {
                Id = "ord-demo-02",
                OrderNumber = "ORD-2026-1002",
                UserId = "user-client-01",
                CustomerName = "Иван Морозов",
                CustomerPhone = "+7 (999) 123-45-67",
                ShippingAddress = "г. Москва, ул. Арбат, д. 24, кв. 10",
                DeliveryMethod = DeliveryMethods.Courier,
                PaymentMethod = "СБП (Система быстрых платежей)",
                PromoCode = "WELCOME10",
                SubtotalAmount = 54990m,
                DiscountAmount = 5499m,
                ShippingCost = 0m,
                TotalAmount = 49491m,
                Status = OrderStatus.Completed,
                CreatedAt = DateTime.UtcNow.AddDays(-9),
                StatusHistory = new()
                {
                    new OrderStatusHistoryItem { Status = OrderStatus.New, Note = "Заказ оформлен", ChangedAt = DateTime.UtcNow.AddDays(-9) },
                    new OrderStatusHistoryItem { Status = OrderStatus.Paid, Note = "Оплачен по СБП", ChangedAt = DateTime.UtcNow.AddDays(-9).AddMinutes(2) },
                    new OrderStatusHistoryItem { Status = OrderStatus.Shipped, Note = "Передан курьеру", ChangedAt = DateTime.UtcNow.AddDays(-8) },
                    new OrderStatusHistoryItem { Status = OrderStatus.Completed, Note = "Вручён получателю", ChangedAt = DateTime.UtcNow.AddDays(-7) }
                },
                Items = new()
                {
                    new OrderItem { ProductId = 11, ProductName = "Беспроводные наушники Apple AirPods Max USB-C Space Gray", ProductImage = "/images/products/airpods-max-midnight.jpg", UnitPrice = 54990m, Quantity = 1 }
                }
            },
            new Order
            {
                Id = "ord-demo-03",
                OrderNumber = "ORD-2026-1003",
                UserId = "user-hist-01",
                CustomerName = "Анна Соколова",
                CustomerPhone = "+7 (916) 442-19-80",
                ShippingAddress = "г. Санкт-Петербург, Невский пр., д. 88, кв. 5",
                DeliveryMethod = DeliveryMethods.Courier,
                PaymentMethod = "Картой онлайн",
                SubtotalAmount = 279990m,
                TotalAmount = 279990m,
                Status = OrderStatus.Completed,
                CreatedAt = DateTime.UtcNow.AddDays(-7),
                StatusHistory = new()
                {
                    new OrderStatusHistoryItem { Status = OrderStatus.New, Note = "Заказ оформлен", ChangedAt = DateTime.UtcNow.AddDays(-7) },
                    new OrderStatusHistoryItem { Status = OrderStatus.Completed, Note = "Доставлен курьером", ChangedAt = DateTime.UtcNow.AddDays(-5) }
                },
                Items = new()
                {
                    new OrderItem { ProductId = 2, ProductName = "ASUS ROG Zephyrus G16 OLED (Core Ultra 9 285H, RTX 4090)", ProductImage = "/images/products/asus-rog-zephyrus-g16.png", UnitPrice = 279990m, Quantity = 1 }
                }
            },
            new Order
            {
                Id = "ord-demo-04",
                OrderNumber = "ORD-2026-1004",
                UserId = "user-hist-02",
                CustomerName = "Дмитрий Корнеев",
                CustomerPhone = "+7 (925) 710-33-12",
                ShippingAddress = "г. Казань, ул. Баумана, д. 15",
                DeliveryMethod = DeliveryMethods.Pickup,
                PaymentMethod = "СБП (Система быстрых платежей)",
                SubtotalAmount = 119990m,
                TotalAmount = 119990m,
                Status = OrderStatus.Shipped,
                CreatedAt = DateTime.UtcNow.AddDays(-5),
                StatusHistory = new()
                {
                    new OrderStatusHistoryItem { Status = OrderStatus.New, Note = "Заказ оформлен", ChangedAt = DateTime.UtcNow.AddDays(-5) },
                    new OrderStatusHistoryItem { Status = OrderStatus.Paid, Note = "Оплата подтверждена", ChangedAt = DateTime.UtcNow.AddDays(-5).AddMinutes(3) },
                    new OrderStatusHistoryItem { Status = OrderStatus.Shipped, Note = "Отправлен в ПВЗ", ChangedAt = DateTime.UtcNow.AddDays(-4) }
                },
                Items = new()
                {
                    new OrderItem { ProductId = 5, ProductName = "Apple iPad Pro 13\" M4 256GB Wi-Fi Space Black", ProductImage = "/images/products/ipad-pro-13-m4.jpg", UnitPrice = 119990m, Quantity = 1 }
                }
            },
            new Order
            {
                Id = "ord-demo-05",
                OrderNumber = "ORD-2026-1005",
                UserId = "user-hist-03",
                CustomerName = "Елена Крылова",
                CustomerPhone = "+7 (903) 881-54-09",
                ShippingAddress = "г. Екатеринбург, ул. Ленина, д. 50, кв. 14",
                DeliveryMethod = DeliveryMethods.Courier,
                PaymentMethod = "Картой онлайн",
                SubtotalAmount = 66980m,
                TotalAmount = 66980m,
                Status = OrderStatus.Completed,
                CreatedAt = DateTime.UtcNow.AddDays(-4),
                StatusHistory = new()
                {
                    new OrderStatusHistoryItem { Status = OrderStatus.New, Note = "Заказ оформлен", ChangedAt = DateTime.UtcNow.AddDays(-4) },
                    new OrderStatusHistoryItem { Status = OrderStatus.Completed, Note = "Доставлен", ChangedAt = DateTime.UtcNow.AddDays(-2) }
                },
                Items = new()
                {
                    new OrderItem { ProductId = 7, ProductName = "Акустическая система Marshall Stanmore III Bluetooth Black", ProductImage = "/images/products/marshall-stanmore-3.jpg", UnitPrice = 36990m, Quantity = 1 },
                    new OrderItem { ProductId = 3, ProductName = "Беспроводные наушники Sony WH-1000XM5 ANC Black", ProductImage = "/images/products/sony-wh-1000xm5.png", UnitPrice = 29990m, Quantity = 1 }
                }
            },
            new Order
            {
                Id = "ord-demo-06",
                OrderNumber = "ORD-2026-1006",
                UserId = "user-hist-04",
                CustomerName = "Максим Орлов",
                CustomerPhone = "+7 (999) 612-88-40",
                ShippingAddress = "г. Новосибирск, Красный пр., д. 31, кв. 22",
                DeliveryMethod = DeliveryMethods.Courier,
                PaymentMethod = "При получении курьеру",
                SubtotalAmount = 84990m,
                TotalAmount = 84990m,
                Status = OrderStatus.Paid,
                CreatedAt = DateTime.UtcNow.AddDays(-3),
                StatusHistory = new()
                {
                    new OrderStatusHistoryItem { Status = OrderStatus.New, Note = "Заказ оформлен", ChangedAt = DateTime.UtcNow.AddDays(-3) },
                    new OrderStatusHistoryItem { Status = OrderStatus.Paid, Note = "Предоплата получена", ChangedAt = DateTime.UtcNow.AddDays(-3).AddMinutes(10) }
                },
                Items = new()
                {
                    new OrderItem { ProductId = 9, ProductName = "Samsung Galaxy S24 Ultra 12/512GB Titanium Gray", ProductImage = "/images/products/galaxy-s24-ultra.jpg", UnitPrice = 84990m, Quantity = 1 }
                }
            },
            new Order
            {
                Id = "ord-demo-07",
                OrderNumber = "ORD-2026-1007",
                UserId = "user-hist-05",
                CustomerName = "Сергей Васильев",
                CustomerPhone = "+7 (915) 334-12-90",
                ShippingAddress = "г. Москва, Ленинградский пр., д. 62",
                DeliveryMethod = DeliveryMethods.Pickup,
                PaymentMethod = "Картой онлайн",
                SubtotalAmount = 21990m,
                TotalAmount = 21990m,
                Status = OrderStatus.New,
                CreatedAt = DateTime.UtcNow.AddHours(-5),
                StatusHistory = new()
                {
                    new OrderStatusHistoryItem { Status = OrderStatus.New, Note = "Ожидает подтверждения менеджера", ChangedAt = DateTime.UtcNow.AddHours(-5) }
                },
                Items = new()
                {
                    new OrderItem { ProductId = 6, ProductName = "Кастомная клавиатура Keychron Q1 Max Wireless 2.4G/BT Hot-Swap Red", ProductImage = "/images/products/keychron-q1-max.jpg", UnitPrice = 21990m, Quantity = 1 }
                }
            }
        };
        _orders.AddRange(histOrders);

        _notifications.AddRange([
            new NotificationItem
            {
                Id = "notif-01",
                UserId = "user-client-01",
                Title = "Заказ принят в доставку",
                Message = "Ваш заказ ORD-2026-1001 укомплектован и передан в курьерскую службу экспресс-доставки. Ожидайте звонка курьера.",
                LinkUrl = "/Order/Details/ord-demo-01",
                IsRead = false,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            },
            new NotificationItem
            {
                Id = "notif-02",
                UserId = "user-client-01",
                Title = "Ответ модератора на отзыв",
                Message = "Специалист контроля качества Роман ответил на ваш отзыв к товару 'Apple iPhone 16 Pro Max'.",
                LinkUrl = "/Catalog/Details/1",
                IsRead = false,
                CreatedAt = DateTime.UtcNow.AddDays(-11)
            }
        ]);

        _favorites.Add(new FavoriteItem { UserId = "user-client-01", ProductId = 3 });
        _favorites.Add(new FavoriteItem { UserId = "user-client-01", ProductId = 10 });

        _chatMessages.AddRange([
            new ChatMessage
            {
                Id = "msg-01",
                SenderId = "user-client-01",
                SenderName = "Иван Морозов",
                SenderRole = UserRoles.Customer,
                Message = "Добрый день! Подскажите, пожалуйста, ожидается ли новое поступление Apple Watch Ultra 2 в матовом черном титане или серия снята с поставок?",
                Timestamp = DateTime.UtcNow.AddHours(-4)
            },
            new ChatMessage
            {
                Id = "msg-02",
                SenderId = "user-mod-01",
                SenderName = "Роман Белов",
                SenderRole = UserRoles.Moderator,
                Message = "Здравствуйте, Иван! Новая официальная партия Apple Watch Ultra 2 Satin Black поступит к нам на склад в начале следующей недели. Рекомендуем нажать 'В лист ожидания' на странице товара — как только мы примем коробки, вам придет мгновенное уведомление.",
                Timestamp = DateTime.UtcNow.AddHours(-3).AddMinutes(15)
            },
            new ChatMessage
            {
                Id = "msg-03",
                SenderId = "user-client-01",
                SenderName = "Иван Морозов",
                SenderRole = UserRoles.Customer,
                Message = "Понял, спасибо большое! И еще вопрос по заказу ORD-2026-1001: успеет ли курьер привезти посылку завтра в первой половине дня?",
                RelatedOrderNumber = "ORD-2026-1001",
                Timestamp = DateTime.UtcNow.AddMinutes(-50)
            },
            new ChatMessage
            {
                Id = "msg-04",
                SenderId = "user-mod-01",
                SenderName = "Роман Белов",
                SenderRole = UserRoles.Moderator,
                Message = "Да, ваш заказ уже передан логистической службе с интервалом доставки с 10:00 до 14:00. Курьер наберет вам за 40 минут до прибытия.",
                RelatedOrderNumber = "ORD-2026-1001",
                Timestamp = DateTime.UtcNow.AddMinutes(-30)
            }
        ]);
    }

    public List<Product> GetAllProducts()
    {
        lock (_lock)
        {
            return _products.OrderBy(p => p.Id).ToList();
        }
    }

    public Product? GetProductById(int id)
    {
        lock (_lock)
        {
            return _products.FirstOrDefault(p => p.Id == id);
        }
    }

    private List<string> NotifyWaitlistIfBackInStockLocked(Product product, int oldStock)
    {
        var notifiedUserIds = new List<string>();
        if (oldStock == 0 && product.StockQuantity > 0)
        {
            var waiting = _waitlist.Where(w => w.ProductId == product.Id && !w.IsNotified).ToList();
            foreach (var item in waiting)
            {
                item.IsNotified = true;
                notifiedUserIds.Add(item.UserId);
                _notifications.Add(new NotificationItem
                {
                    UserId = item.UserId,
                    Title = "Товар снова в наличии!",
                    Message = $"Товар '{product.Name}' из вашего листа ожидания поступил на склад ({product.StockQuantity} шт.). Спешите оформить заказ!",
                    LinkUrl = $"/Catalog/Details/{product.Id}"
                });
            }
        }
        return notifiedUserIds;
    }

    public void UpdateProductStock(int id, int newStock)
    {
        UpdateProductStockWithNotifications(id, newStock);
    }

    public List<string> UpdateProductStockWithNotifications(int id, int newStock)
    {
        lock (_lock)
        {
            var p = _products.FirstOrDefault(x => x.Id == id);
            if (p == null) return new List<string>();

            int oldStock = p.StockQuantity;
            p.StockQuantity = Math.Max(0, newStock);
            return NotifyWaitlistIfBackInStockLocked(p, oldStock);
        }
    }

    public void UpdateProduct(Product product)
    {
        lock (_lock)
        {
            var existing = _products.FirstOrDefault(p => p.Id == product.Id);
            if (existing != null)
            {
                int oldStock = existing.StockQuantity;
                existing.Name = product.Name;
                existing.Category = product.Category;
                existing.Brand = product.Brand;
                existing.ProductType = product.ProductType;
                existing.ReleaseYear = product.ReleaseYear;
                existing.WarrantyMonths = product.WarrantyMonths;
                existing.Tags = product.Tags;
                existing.ShortDescription = product.ShortDescription;
                existing.FullDescription = product.FullDescription;
                existing.Price = product.Price;
                existing.StockQuantity = Math.Max(0, product.StockQuantity);
                existing.ImageUrl = product.ImageUrl;
                existing.IsFeatured = product.IsFeatured;
                existing.Specifications = product.Specifications;

                NotifyWaitlistIfBackInStockLocked(existing, oldStock);
            }
        }
    }

    public Product AddProduct(Product product)
    {
        lock (_lock)
        {
            var nextId = _products.Count > 0 ? _products.Max(p => p.Id) + 1 : 1;
            product.Id = nextId;
            product.StockQuantity = Math.Max(0, product.StockQuantity);
            product.CreatedAt = DateTime.UtcNow;
            _products.Add(product);
            return product;
        }
    }

    public bool DeleteProduct(int id)
    {
        lock (_lock)
        {
            var product = _products.FirstOrDefault(p => p.Id == id);
            if (product == null) return false;

            _products.Remove(product);
            _reviews.RemoveAll(r => r.ProductId == id);
            _favorites.RemoveAll(f => f.ProductId == id);
            _waitlist.RemoveAll(w => w.ProductId == id);
            foreach (var cart in _carts.Values)
            {
                cart.Items.RemoveAll(i => i.ProductId == id);
            }
            foreach (var comp in _comparisons.Values)
            {
                comp.RemoveAll(pid => pid == id);
            }
            return true;
        }
    }

    public List<User> GetAllUsers()
    {
        lock (_lock)
        {
            return _users.ToList();
        }
    }

    public User? GetUserByEmail(string email)
    {
        lock (_lock)
        {
            return _users.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        }
    }

    public User? GetUserById(string id)
    {
        lock (_lock)
        {
            return _users.FirstOrDefault(u => u.Id == id);
        }
    }

    public void AddUser(User user)
    {
        lock (_lock)
        {
            if (user.Roles.Count == 0)
            {
                user.Roles = [string.IsNullOrWhiteSpace(user.Role) ? UserRoles.Customer : user.Role];
            }
            else if (string.IsNullOrWhiteSpace(user.Role))
            {
                user.Role = user.Roles[0];
            }
            _users.Add(user);
        }
    }

    private static void SyncPrimaryRole(User user)
    {
        if (user.Roles.Count == 0)
        {
            user.Roles.Add(UserRoles.Customer);
        }

        if (user.Roles.Contains(UserRoles.Admin, StringComparer.OrdinalIgnoreCase))
            user.Role = UserRoles.Admin;
        else if (user.Roles.Contains(UserRoles.Moderator, StringComparer.OrdinalIgnoreCase))
            user.Role = UserRoles.Moderator;
        else
            user.Role = user.Roles[0];
    }

    public List<string> GetAllRoles()
    {
        lock (_lock)
        {
            return _roles.ToList();
        }
    }

    public (bool Success, string? Error) CreateRole(string roleName)
    {
        lock (_lock)
        {
            var clean = (roleName ?? string.Empty).Trim();
            if (clean.Length < 2 || clean.Length > 32)
            {
                return (false, "Название роли должно содержать от 2 до 32 символов.");
            }

            if (_roles.Any(r => r.Equals(clean, StringComparison.OrdinalIgnoreCase)))
            {
                return (false, $"Роль «{clean}» уже существует.");
            }

            _roles.Add(clean);
            return (true, null);
        }
    }

    public (bool Success, string? Error) DeleteRole(string roleName)
    {
        lock (_lock)
        {
            var clean = (roleName ?? string.Empty).Trim();
            if (UserRoles.All.Contains(clean, StringComparer.OrdinalIgnoreCase))
            {
                return (false, "Системные роли (Admin, Moderator, Customer) удалить нельзя.");
            }

            var existing = _roles.FirstOrDefault(r => r.Equals(clean, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
            {
                return (false, "Роль не найдена.");
            }

            _roles.Remove(existing);
            foreach (var u in _users)
            {
                var roles = u.GetEffectiveRoles();
                roles.RemoveAll(r => r.Equals(existing, StringComparison.OrdinalIgnoreCase));
                u.Roles = roles;
                SyncPrimaryRole(u);
            }

            return (true, null);
        }
    }

    public void UpdateUserRole(string userId, string newRole)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == userId);
            var matchedRole = _roles.FirstOrDefault(r => r.Equals(newRole?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (user != null && matchedRole != null)
            {
                user.Role = matchedRole;
                var roles = user.GetEffectiveRoles();
                if (!roles.Contains(matchedRole, StringComparer.OrdinalIgnoreCase))
                {
                    roles.Insert(0, matchedRole);
                }
                else
                {
                    // Ставим выбранную роль первой, а остальные доп. роли оставляем
                    roles.RemoveAll(r => r.Equals(matchedRole, StringComparison.OrdinalIgnoreCase));
                    roles.Insert(0, matchedRole);
                }
                // Если переключаем системную роль (Admin/Moderator/Customer), старую системную убираем, чтобы права не зависли
                if (UserRoles.All.Contains(matchedRole))
                {
                    roles.RemoveAll(r => UserRoles.All.Contains(r) && !r.Equals(matchedRole, StringComparison.OrdinalIgnoreCase));
                }
                user.Roles = roles;
            }
        }
    }

    public (bool Success, string? Error) AddRoleToUser(string userId, string roleName)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user == null) return (false, "Пользователь не найден.");

            var matchedRole = _roles.FirstOrDefault(r => r.Equals(roleName?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (matchedRole == null) return (false, "Указанная роль не существует.");

            var roles = user.GetEffectiveRoles();
            if (roles.Any(r => r.Equals(matchedRole, StringComparison.OrdinalIgnoreCase)))
            {
                return (false, $"У пользователя уже есть роль «{matchedRole}».");
            }

            roles.Add(matchedRole);
            user.Roles = roles;
            SyncPrimaryRole(user);
            return (true, null);
        }
    }

    public (bool Success, string? Error) RemoveRoleFromUser(string userId, string roleName)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user == null) return (false, "Пользователь не найден.");

            var roles = user.GetEffectiveRoles();
            var target = roles.FirstOrDefault(r => r.Equals(roleName?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (target == null) return (false, "У пользователя нет такой роли.");

            if (roles.Count <= 1)
            {
                return (false, "У пользователя должна оставаться хотя бы одна роль.");
            }

            if (target.Equals(UserRoles.Admin, StringComparison.OrdinalIgnoreCase))
            {
                var adminCount = _users.Count(u => u.GetEffectiveRoles().Contains(UserRoles.Admin, StringComparer.OrdinalIgnoreCase));
                if (adminCount <= 1)
                {
                    return (false, "В магазине должен оставаться хотя бы один Администратор.");
                }
            }

            roles.Remove(target);
            user.Roles = roles;
            SyncPrimaryRole(user);
            return (true, null);
        }
    }

    public void UpdateUserPassword(string userId, string newPasswordHash)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user != null)
            {
                user.PasswordHash = newPasswordHash;
            }
        }
    }

    public bool DeleteUser(string userId)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user == null) return false;
            _users.Remove(user);
            return true;
        }
    }

    public Cart GetCart(string userId)
    {
        lock (_lock)
        {
            if (!_carts.TryGetValue(userId, out var cart))
            {
                cart = new Cart { UserId = userId };
                _carts[userId] = cart;
            }
            else
            {

                for (int i = cart.Items.Count - 1; i >= 0; i--)
                {
                    var item = cart.Items[i];
                    var prod = _products.FirstOrDefault(p => p.Id == item.ProductId);
                    if (prod == null || prod.IsOutOfStock)
                    {
                        cart.Items.RemoveAt(i);
                        continue;
                    }
                    item.ProductName = prod.Name;
                    item.ProductImage = prod.ImageUrl;
                    item.UnitPrice = prod.EffectivePrice;
                    if (item.Quantity > prod.StockQuantity)
                    {
                        item.Quantity = prod.StockQuantity;
                    }
                }
            }
            return cart;
        }
    }

    public void AddToCart(string userId, int productId, int quantity)
    {
        lock (_lock)
        {
            if (quantity <= 0) return;
            quantity = Math.Min(quantity, 100);

            var product = _products.FirstOrDefault(p => p.Id == productId);
            if (product == null || product.IsOutOfStock) return;

            var cart = GetCart(userId);
            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                long desired = (long)item.Quantity + quantity;
                item.Quantity = (int)Math.Min((long)product.StockQuantity, desired);
                item.UnitPrice = product.EffectivePrice;
            }
            else
            {
                cart.Items.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ProductImage = product.ImageUrl,
                    UnitPrice = product.EffectivePrice,
                    Quantity = (int)Math.Min((long)product.StockQuantity, (long)quantity)
                });
            }
        }
    }

    public void UpdateCartItemQuantity(string userId, int productId, int quantity)
    {
        lock (_lock)
        {
            var cart = GetCart(userId);
            var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
            if (item != null)
            {
                if (quantity <= 0)
                {
                    cart.Items.Remove(item);
                }
                else
                {
                    var product = _products.FirstOrDefault(p => p.Id == productId);
                    if (product == null || product.IsOutOfStock)
                    {
                        cart.Items.Remove(item);
                        return;
                    }
                    int safeQuantity = Math.Min(quantity, Math.Min(100, product.StockQuantity));
                    item.Quantity = Math.Max(1, safeQuantity);
                    item.UnitPrice = product.EffectivePrice;
                }
            }
        }
    }

    public void RemoveFromCart(string userId, int productId)
    {
        lock (_lock)
        {
            var cart = GetCart(userId);
            cart.Items.RemoveAll(i => i.ProductId == productId);
        }
    }

    public void ClearCart(string userId)
    {
        lock (_lock)
        {
            if (_carts.TryGetValue(userId, out var cart))
            {
                cart.Items.Clear();
            }
        }
    }

    public PromoCodeInfo? FindPromoCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var clean = code.Trim();
        return _promoCodes.FirstOrDefault(p => p.Code.Equals(clean, StringComparison.OrdinalIgnoreCase));
    }

    public List<PromoCodeInfo> GetAvailablePromoCodes() => _promoCodes.ToList();

    public (bool success, string? error, Order? order) CreateOrderAtomic(
        string userId,
        string customerName,
        string customerPhone,
        string address,
        string paymentMethod,
        string? comment,
        string deliveryMethod = DeliveryMethods.Courier,
        string? promoCode = null)
    {
        // Всё делаем под общим локом: проверяем остатки, списываем со склада, создаем заказ и очищаем корзину
        lock (_lock)
        {
            var cart = GetCart(userId);
            if (cart.Items.Count == 0)
            {
                return (false, "Корзина пуста. Невозможно оформить заказ.", null);
            }

            if (cart.Items.Any(i => i.Quantity <= 0))
            {
                return (false, "Некорректное количество товаров в корзине.", null);
            }

            foreach (var item in cart.Items)
            {
                var prod = _products.FirstOrDefault(p => p.Id == item.ProductId);
                if (prod == null)
                {
                    return (false, $"Товар '{item.ProductName}' больше не существует.", null);
                }
                if (prod.StockQuantity < item.Quantity)
                {
                    return (false, $"Недостаточно товара '{prod.Name}' на складе (в наличии: {prod.StockQuantity} шт., запрошено: {item.Quantity} шт.).", null);
                }
            }

            var orderItems = new List<OrderItem>();
            decimal subtotal = 0;

            foreach (var item in cart.Items)
            {
                var prod = _products.First(p => p.Id == item.ProductId);
                prod.StockQuantity -= item.Quantity;

                var unitPrice = prod.EffectivePrice;
                var oi = new OrderItem
                {
                    ProductId = prod.Id,
                    ProductName = prod.Name,
                    ProductImage = prod.ImageUrl,
                    UnitPrice = unitPrice,
                    Quantity = item.Quantity
                };
                orderItems.Add(oi);
                subtotal += oi.TotalPrice;
            }

            decimal discountAmount = 0m;
            bool freeShipPromo = false;
            string? appliedPromoCode = null;

            if (!string.IsNullOrWhiteSpace(promoCode))
            {
                var promo = FindPromoCode(promoCode);
                if (promo != null && subtotal >= promo.MinOrderAmount)
                {
                    appliedPromoCode = promo.Code;
                    freeShipPromo = promo.FreeShipping;
                    if (promo.DiscountPercent > 0)
                    {
                        discountAmount = Math.Round(subtotal * promo.DiscountPercent / 100m, 0);
                    }
                }
            }

            var effectiveDelivery = deliveryMethod == DeliveryMethods.Pickup
                ? DeliveryMethods.Pickup
                : DeliveryMethods.Courier;
            var shippingCost = DeliveryMethods.CalculateShipping(subtotal - discountAmount, effectiveDelivery, freeShipPromo);
            var totalSum = Math.Max(0m, subtotal - discountAmount + shippingCost);

            _orderCounter++;
            var now = DateTime.UtcNow;
            var order = new Order
            {
                Id = Guid.NewGuid().ToString(),
                OrderNumber = $"ORD-2026-{_orderCounter}",
                UserId = userId,
                CustomerName = customerName,
                CustomerPhone = customerPhone,
                ShippingAddress = effectiveDelivery == DeliveryMethods.Pickup && string.IsNullOrWhiteSpace(address)
                    ? "Пункт выдачи ELECTROCORE (Москва, Пресненская наб., 12)"
                    : address,
                DeliveryMethod = effectiveDelivery,
                PaymentMethod = paymentMethod,
                Comment = comment,
                PromoCode = appliedPromoCode,
                SubtotalAmount = subtotal,
                DiscountAmount = discountAmount,
                ShippingCost = shippingCost,
                Status = OrderStatus.New,
                TotalAmount = totalSum,
                Items = orderItems,
                CreatedAt = now,
                StatusHistory = new()
                {
                    new OrderStatusHistoryItem
                    {
                        Status = OrderStatus.New,
                        Note = appliedPromoCode != null
                            ? $"Заказ оформлен с промокодом {appliedPromoCode}"
                            : "Заказ оформлен на сайте",
                        ChangedAt = now
                    }
                }
            };

            _orders.Add(order);

            cart.Items.Clear();

            _notifications.Add(new NotificationItem
            {
                UserId = userId,
                Title = "Заказ успешно создан!",
                Message = $"Ваш заказ {order.OrderNumber} на сумму {order.TotalAmount:N0} ₽ успешно оформлен. Спасибо за покупку!",
                LinkUrl = $"/Order/Details/{order.Id}",
                IsRead = false
            });

            return (true, null, order);
        }
    }

    public List<Order> GetAllOrders()
    {
        lock (_lock)
        {
            return _orders.OrderByDescending(o => o.CreatedAt).ToList();
        }
    }

    public List<Order> GetUserOrders(string userId)
    {
        lock (_lock)
        {
            return _orders.Where(o => o.UserId == userId).OrderByDescending(o => o.CreatedAt).ToList();
        }
    }

    public Order? GetOrderById(string id)
    {
        lock (_lock)
        {
            return _orders.FirstOrDefault(o => o.Id == id);
        }
    }

    public Order? GetOrderByNumber(string orderNumber)
    {
        lock (_lock)
        {
            return _orders.FirstOrDefault(o => o.OrderNumber.Equals(orderNumber, StringComparison.OrdinalIgnoreCase));
        }
    }

    private void RestoreOrderItemsToStock(Order order)
    {
        foreach (var item in order.Items)
        {
            var prod = _products.FirstOrDefault(p => p.Id == item.ProductId);
            if (prod != null)
            {
                int oldStock = prod.StockQuantity;
                prod.StockQuantity += item.Quantity;
                NotifyWaitlistIfBackInStockLocked(prod, oldStock);
            }
        }
    }

    public void UpdateOrderStatus(string orderId, string newStatus)
    {
        lock (_lock)
        {
            var order = _orders.FirstOrDefault(o => o.Id == orderId);
            if (order != null && OrderStatus.All.Contains(newStatus))
            {
                var oldStatus = order.Status;
                if (oldStatus == newStatus) return;

                if (oldStatus != OrderStatus.Cancelled && newStatus == OrderStatus.Cancelled)
                {
                    RestoreOrderItemsToStock(order);
                }

                order.Status = newStatus;
                order.StatusHistory.Add(new OrderStatusHistoryItem
                {
                    Status = newStatus,
                    Note = $"Статус изменён сотрудником магазина ({oldStatus} → {newStatus})",
                    ChangedAt = DateTime.UtcNow
                });
                _notifications.Add(new NotificationItem
                {
                    UserId = order.UserId,
                    Title = $"Статус заказа {order.OrderNumber} изменен",
                    Message = $"Новый статус вашего заказа: {newStatus}.",
                    LinkUrl = $"/Order/Details/{order.Id}"
                });
            }
        }
    }

    public (bool success, string? error) EditOrder(
        string orderId,
        string customerName,
        string customerPhone,
        string shippingAddress,
        string deliveryMethod,
        string paymentMethod,
        string? comment,
        string status)
    {
        lock (_lock)
        {
            var order = _orders.FirstOrDefault(o => o.Id == orderId);
            if (order == null) return (false, "Заказ не найден.");
            if (!OrderStatus.All.Contains(status)) return (false, "Недопустимый статус заказа.");

            var oldStatus = order.Status;
            if (oldStatus != OrderStatus.Cancelled && status == OrderStatus.Cancelled)
            {
                RestoreOrderItemsToStock(order);
            }

            var effectiveDelivery = deliveryMethod == DeliveryMethods.Pickup
                ? DeliveryMethods.Pickup
                : DeliveryMethods.Courier;

            var promo = FindPromoCode(order.PromoCode);
            var freeShipPromo = promo?.FreeShipping ?? false;
            var subtotal = order.SubtotalAmount > 0 ? order.SubtotalAmount : order.Items.Sum(i => i.TotalPrice);
            var shippingCost = DeliveryMethods.CalculateShipping(subtotal - order.DiscountAmount, effectiveDelivery, freeShipPromo);

            order.CustomerName = customerName.Trim();
            order.CustomerPhone = customerPhone.Trim();
            order.DeliveryMethod = effectiveDelivery;
            order.ShippingAddress = effectiveDelivery == DeliveryMethods.Pickup && string.IsNullOrWhiteSpace(shippingAddress)
                ? "Пункт выдачи ELECTROCORE (Москва, Пресненская наб., 12)"
                : shippingAddress.Trim();
            order.PaymentMethod = paymentMethod.Trim();
            order.Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            order.ShippingCost = shippingCost;
            order.TotalAmount = Math.Max(0m, subtotal - order.DiscountAmount + shippingCost);
            order.Status = status;

            var note = oldStatus != status
                ? $"Заказ отредактирован сотрудником магазина (статус: {oldStatus} → {status})"
                : "Параметры заказа (получатель/адрес/доставка) обновлены сотрудником магазина";

            order.StatusHistory.Add(new OrderStatusHistoryItem
            {
                Status = status,
                Note = note,
                ChangedAt = DateTime.UtcNow
            });

            if (oldStatus != status)
            {
                _notifications.Add(new NotificationItem
                {
                    UserId = order.UserId,
                    Title = $"Заказ {order.OrderNumber} обновлён",
                    Message = $"Статус заказа изменён на «{status}», детали уточнены менеджером.",
                    LinkUrl = $"/Order/Details/{order.Id}"
                });
            }

            return (true, null);
        }
    }

    public (bool success, string? error) CancelOrder(string orderId, string userId, bool isStaff)
    {
        lock (_lock)
        {
            var order = _orders.FirstOrDefault(o => o.Id == orderId);
            if (order == null) return (false, "Заказ не найден.");
            if (!isStaff && order.UserId != userId) return (false, "Нет доступа к этому заказу.");
            if (order.Status == OrderStatus.Cancelled) return (false, "Заказ уже отменён.");
            if (order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Completed)
            {
                return (false, "Нельзя отменить заказ, который уже передан в доставку или доставлен.");
            }

            RestoreOrderItemsToStock(order);
            order.Status = OrderStatus.Cancelled;
            order.StatusHistory.Add(new OrderStatusHistoryItem
            {
                Status = OrderStatus.Cancelled,
                Note = isStaff ? "Отменён администратором" : "Отменён покупателем",
                ChangedAt = DateTime.UtcNow
            });
            _notifications.Add(new NotificationItem
            {
                UserId = order.UserId,
                Title = $"Заказ {order.OrderNumber} отменён",
                Message = "Заказ отменён, товары возвращены на склад.",
                LinkUrl = $"/Order/Details/{order.Id}"
            });
            return (true, null);
        }
    }

    public (bool success, string? error) MarkOrderPaid(string orderId, string userId, bool isStaff)
    {
        lock (_lock)
        {
            var order = _orders.FirstOrDefault(o => o.Id == orderId);
            if (order == null) return (false, "Заказ не найден.");
            if (!isStaff && order.UserId != userId) return (false, "Нет доступа к этому заказу.");
            if (order.Status == OrderStatus.Cancelled) return (false, "Отменённый заказ нельзя оплатить.");
            if (order.Status != OrderStatus.New) return (true, null);

            order.Status = OrderStatus.Paid;
            order.StatusHistory.Add(new OrderStatusHistoryItem
            {
                Status = OrderStatus.Paid,
                Note = $"Оплата подтверждена ({order.PaymentMethod})",
                ChangedAt = DateTime.UtcNow
            });
            _notifications.Add(new NotificationItem
            {
                UserId = order.UserId,
                Title = $"Оплата заказа {order.OrderNumber} подтверждена",
                Message = $"Платёж на сумму {order.TotalAmount:N0} ₽ успешно проведён.",
                LinkUrl = $"/Order/Details/{order.Id}"
            });
            return (true, null);
        }
    }

    public bool DeleteOrder(string orderId)
    {
        lock (_lock)
        {
            var order = _orders.FirstOrDefault(o => o.Id == orderId);
            if (order != null)
            {
                _orders.Remove(order);
                return true;
            }
            return false;
        }
    }

    public List<Review> GetAllReviews()
    {
        lock (_lock)
        {
            return _reviews
                .OrderBy(r => !string.IsNullOrEmpty(r.ModeratorReply))
                .ThenByDescending(r => r.CreatedAt)
                .ToList();
        }
    }

    public Review? GetReviewById(string reviewId)
    {
        lock (_lock)
        {
            return _reviews.FirstOrDefault(r => r.Id == reviewId);
        }
    }

    public List<Review> GetProductReviews(int productId)
    {
        lock (_lock)
        {
            return _reviews.Where(r => r.ProductId == productId).OrderByDescending(r => r.CreatedAt).ToList();
        }
    }

    public void AddReview(Review review)
    {
        lock (_lock)
        {
            _reviews.Add(review);
        }
    }

    public void ReplyToReview(string reviewId, string moderatorName, string reply)
    {
        lock (_lock)
        {
            var rev = _reviews.FirstOrDefault(r => r.Id == reviewId);
            if (rev != null)
            {
                var isFirstReply = string.IsNullOrEmpty(rev.ModeratorReply);
                rev.ModeratorReply = reply;
                rev.ModeratorName = moderatorName;
                rev.ModeratorReplyAt = DateTime.UtcNow;

                if (isFirstReply)
                {
                    _notifications.Add(new NotificationItem
                    {
                        UserId = rev.UserId,
                        Title = "Ответ на ваш отзыв",
                        Message = $"Модератор {moderatorName} оставил официальный ответ на ваш отзыв.",
                        LinkUrl = $"/Catalog/Details/{rev.ProductId}"
                    });
                }
            }
        }
    }

    public bool DeleteReview(string reviewId)
    {
        lock (_lock)
        {
            var rev = _reviews.FirstOrDefault(r => r.Id == reviewId);
            if (rev == null) return false;
            _reviews.Remove(rev);
            return true;
        }
    }

    public List<int> GetUserFavoriteProductIds(string userId)
    {
        lock (_lock)
        {
            return _favorites.Where(f => f.UserId == userId).Select(f => f.ProductId).ToList();
        }
    }

    public bool ToggleFavorite(string userId, int productId)
    {
        lock (_lock)
        {
            var existing = _favorites.FirstOrDefault(f => f.UserId == userId && f.ProductId == productId);
            if (existing != null)
            {
                _favorites.Remove(existing);
                return false;
            }
            else
            {
                _favorites.Add(new FavoriteItem { UserId = userId, ProductId = productId });
                return true;
            }
        }
    }

    public List<int> GetUserComparisonProductIds(string userId)
    {
        lock (_lock)
        {
            if (!_comparisons.TryGetValue(userId, out var list))
            {
                list = new List<int>();
                _comparisons[userId] = list;
            }
            return list.ToList();
        }
    }

    public bool ToggleComparison(string userId, int productId)
    {
        lock (_lock)
        {
            var product = _products.FirstOrDefault(p => p.Id == productId);
            if (product == null) return false;

            if (!_comparisons.TryGetValue(userId, out var list))
            {
                list = new List<int>();
                _comparisons[userId] = list;
            }

            if (list.Contains(productId))
            {
                list.Remove(productId);
                return false;
            }
            else
            {
                // В сравнении держим максимум 4 товара на один тип устройства (если больше - выкидываем самый старый)
                var targetType = ProductTypes.ResolveProductType(product);
                var sameTypeIds = list
                    .Where(id =>
                    {
                        var existingProd = _products.FirstOrDefault(p => p.Id == id);
                        return existingProd != null &&
                               ProductTypes.ResolveProductType(existingProd).Equals(targetType, StringComparison.OrdinalIgnoreCase);
                    })
                    .ToList();

                while (sameTypeIds.Count >= 4)
                {
                    var oldestId = sameTypeIds[0];
                    sameTypeIds.RemoveAt(0);
                    list.Remove(oldestId);
                }

                list.Add(productId);
                return true;
            }
        }
    }

    public void ClearComparison(string userId, string? productType = null)
    {
        lock (_lock)
        {
            if (!_comparisons.TryGetValue(userId, out var list)) return;

            if (string.IsNullOrWhiteSpace(productType))
            {
                list.Clear();
                return;
            }

            list.RemoveAll(id =>
            {
                var p = _products.FirstOrDefault(x => x.Id == id);
                return p != null && ProductTypes.ResolveProductType(p).Equals(productType.Trim(), StringComparison.OrdinalIgnoreCase);
            });
        }
    }

    public List<WaitlistItem> GetUserWaitlist(string userId)
    {
        lock (_lock)
        {
            return _waitlist.Where(w => w.UserId == userId).ToList();
        }
    }

    public bool AddToWaitlist(string userId, string userEmail, int productId)
    {
        lock (_lock)
        {
            var existing = _waitlist.FirstOrDefault(w => w.UserId == userId && w.ProductId == productId);
            if (existing == null)
            {
                _waitlist.Add(new WaitlistItem
                {
                    UserId = userId,
                    UserEmail = userEmail,
                    ProductId = productId
                });
                return true;
            }
            return false;
        }
    }

    public void RemoveFromWaitlist(string userId, int productId)
    {
        lock (_lock)
        {
            _waitlist.RemoveAll(w => w.UserId == userId && w.ProductId == productId);
        }
    }

    public List<NotificationItem> GetUserNotifications(string userId)
    {
        lock (_lock)
        {
            return _notifications.Where(n => n.UserId == userId).OrderByDescending(n => n.CreatedAt).ToList();
        }
    }

    public void AddNotification(NotificationItem notification)
    {
        lock (_lock)
        {
            _notifications.Add(notification);
        }
    }

    public void MarkNotificationRead(string userId, string notificationId)
    {
        lock (_lock)
        {
            var notif = _notifications.FirstOrDefault(n => n.UserId == userId && n.Id == notificationId);
            if (notif != null)
            {
                notif.IsRead = true;
            }
        }
    }

    public void MarkNotificationsReadBatch(string userId, List<string> notificationIds)
    {
        lock (_lock)
        {
            foreach (var id in notificationIds)
            {
                var notif = _notifications.FirstOrDefault(n => n.UserId == userId && n.Id == id);
                if (notif != null)
                {
                    notif.IsRead = true;
                }
            }
        }
    }

    public List<ChatMessage> GetChatMessages(bool supportOnly = false)
    {
        lock (_lock)
        {
            if (supportOnly)
            {
                return _chatMessages.Where(m => m.IsSupportTicket).OrderBy(m => m.Timestamp).ToList();
            }
            return _chatMessages.OrderBy(m => m.Timestamp).ToList();
        }
    }

    public ChatMessage? GetChatMessageById(string messageId)
    {
        lock (_lock)
        {
            return _chatMessages.FirstOrDefault(m => m.Id == messageId);
        }
    }

    public void AddChatMessage(ChatMessage message)
    {
        lock (_lock)
        {
            _chatMessages.Add(message);
        }
    }

    public bool DeleteChatMessage(string messageId)
    {
        lock (_lock)
        {
            var msg = _chatMessages.FirstOrDefault(m => m.Id == messageId);
            if (msg == null) return false;
            _chatMessages.Remove(msg);
            return true;
        }
    }

    public bool SetChatMessageResolved(string messageId, bool isResolved)
    {
        lock (_lock)
        {
            var msg = _chatMessages.FirstOrDefault(m => m.Id == messageId);
            if (msg == null) return false;
            msg.IsResolved = isResolved;
            return true;
        }
    }
}

