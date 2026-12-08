
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Restaurant.Application.Common;
using Restaurant.Domain.Entities;
using Restaurant.Domain.Enums;
using Restaurant.Infrastructure.Identity;

namespace Restaurant.Infrastructure.Data.Seed;

public static class DbSeeder
{
    private const string CustomerEmail = "customer@restaurant.com";
    private const string CustomerPassword = "Customer@123";

    private const string StaffEmail = "staff@restaurant.com";
    private const string StaffPassword = "Staff@123";

    // ============================================================
    // نقطة الدخول الرئيسية
    // ============================================================

    public static async Task SeedAsync(
        IServiceProvider services,
        SeedOptions options)
    {
        using var scope = services.CreateScope();

        var provider = scope.ServiceProvider;

        var context = provider.GetRequiredService<AppDbContext>();

        var userManager =
            provider.GetRequiredService<UserManager<ApplicationUser>>();

        var roleManager =
            provider.GetRequiredService<RoleManager<ApplicationRole>>();

        await context.Database.MigrateAsync();

        await SeedRolesAsync(roleManager);

        if (!string.IsNullOrWhiteSpace(options.AdminEmail) &&
            !string.IsNullOrWhiteSpace(options.AdminPassword))
        {
            await SeedUserAsync(
                userManager,
                options.AdminEmail,
                "System Admin",
                options.AdminPassword,
                ApplicationRole.Names.Admin);
        }

        if (!options.IncludeDemoData)
            return;

        await SeedUserAsync(
            userManager,
            CustomerEmail,
            "Demo Customer",
            CustomerPassword,
            ApplicationRole.Names.Customer);

        await SeedMenuAsync(context);

        await SeedTablesAsync(context);

        await SeedPromoCodesAsync(context);

        await SeedMoreMenuAsync(context);

        await SeedExtraPromoCodesAsync(context);

        await SeedSampleActivityAsync(context, userManager);

        // البيانات الكبيرة الاختيارية
        if (options.IncludeBulkData)
            await SeedBulkActivityAsync(context, userManager);
    }

    // ============================================================
    // إنشاء الأدوار الأساسية
    // ============================================================

    private static async Task SeedRolesAsync(
        RoleManager<ApplicationRole> roleManager)
    {
        var roles = new Dictionary<string, string>
        {
            [ApplicationRole.Names.Admin] = "Full system access",
            [ApplicationRole.Names.Staff] = "Manage orders and reservations",
            [ApplicationRole.Names.Customer] = "Regular customer"
        };

        foreach (var (name, description) in roles)
        {
            if (await roleManager.RoleExistsAsync(name))
                continue;

            var result = await roleManager.CreateAsync(
                new ApplicationRole
                {
                    Name = name,
                    Description = description
                });

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    result.Errors.Select(e => e.Description));

                throw new InvalidOperationException(
                    $"Failed to create role {name}: {errors}");
            }
        }
    }

    // ============================================================
    // إنشاء مستخدم وإضافته للدور المحدد
    // ============================================================

    private static async Task SeedUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string password,
        string role)
    {
        email = email.Trim();

        var existingUser =
            await userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            if (!await userManager.IsInRoleAsync(existingUser, role))
            {
                var roleResult =
                    await userManager.AddToRoleAsync(existingUser, role);

                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(
                        ", ",
                        roleResult.Errors.Select(e => e.Description));

                    throw new InvalidOperationException(
                        $"Failed to assign role {role} to {email}: {errors}");
                }
            }

            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                ", ",
                result.Errors.Select(e => e.Description));

            throw new InvalidOperationException(
                $"Failed to seed user {email}: {errors}");
        }

        var addRoleResult =
            await userManager.AddToRoleAsync(user, role);

        if (!addRoleResult.Succeeded)
        {
            var errors = string.Join(
                ", ",
                addRoleResult.Errors.Select(e => e.Description));

            throw new InvalidOperationException(
                $"Failed to assign role {role} to {email}: {errors}");
        }
    }

    // ============================================================
    // تعبئة التصنيفات والأصناف الأساسية
    // ============================================================

    private static async Task SeedMenuAsync(AppDbContext context)
    {
        if (await context.Categories.AnyAsync())
            return;

        var categories = new List<Category>
        {
            new()
            {
                Name = "Starters",
                Description = "Light bites to begin your meal",
                DisplayOrder = 1,
                MenuItems = new List<MenuItem>
                {
                    new()
                    {
                        Name = "Crispy Calamari",
                        Description = "Golden fried calamari served with garlic aioli.",
                        Ingredients = "Squid, flour, garlic, lemon",
                        Price = 120
                    },
                    new()
                    {
                        Name = "Bruschetta",
                        Description = "Toasted bread topped with fresh tomato and basil.",
                        Ingredients = "Bread, tomato, basil, olive oil",
                        Price = 85
                    },
                    new()
                    {
                        Name = "Cream of Mushroom Soup",
                        Description = "Velvety soup made with fresh mushrooms.",
                        Ingredients = "Mushroom, cream, onion, butter",
                        Price = 70
                    }
                }
            },

            new()
            {
                Name = "Main Courses",
                Description = "Our signature hearty dishes",
                DisplayOrder = 2,
                MenuItems = new List<MenuItem>
                {
                    new()
                    {
                        Name = "Grilled Ribeye Steak",
                        Description = "300g ribeye grilled to your liking with herb butter.",
                        Ingredients = "Beef, butter, rosemary, garlic",
                        Price = 380
                    },
                    new()
                    {
                        Name = "Chicken Alfredo",
                        Description = "Fettuccine in creamy parmesan sauce with grilled chicken.",
                        Ingredients = "Pasta, chicken, cream, parmesan",
                        Price = 190
                    },
                    new()
                    {
                        Name = "Margherita Pizza",
                        Description = "Classic pizza with mozzarella and fresh basil.",
                        Ingredients = "Dough, tomato sauce, mozzarella, basil",
                        Price = 150
                    },
                    new()
                    {
                        Name = "Grilled Salmon",
                        Description = "Atlantic salmon with lemon butter and steamed vegetables.",
                        Ingredients = "Salmon, lemon, butter, vegetables",
                        Price = 310
                    }
                }
            },

            new()
            {
                Name = "Desserts",
                Description = "Sweet endings",
                DisplayOrder = 3,
                MenuItems = new List<MenuItem>
                {
                    new()
                    {
                        Name = "Chocolate Lava Cake",
                        Description = "Warm chocolate cake with a molten center.",
                        Ingredients = "Chocolate, eggs, butter, flour",
                        Price = 95
                    },
                    new()
                    {
                        Name = "Tiramisu",
                        Description = "Italian coffee-flavored layered dessert.",
                        Ingredients = "Mascarpone, coffee, ladyfingers, cocoa",
                        Price = 90
                    },
                    new()
                    {
                        Name = "Cheesecake",
                        Description = "Creamy New York style cheesecake with berry sauce.",
                        Ingredients = "Cream cheese, biscuit, berries",
                        Price = 85
                    }
                }
            },

            new()
            {
                Name = "Drinks",
                Description = "Refreshing beverages",
                DisplayOrder = 4,
                MenuItems = new List<MenuItem>
                {
                    new()
                    {
                        Name = "Fresh Orange Juice",
                        Description = "Freshly squeezed orange juice.",
                        Ingredients = "Orange",
                        Price = 45
                    },
                    new()
                    {
                        Name = "Mint Lemonade",
                        Description = "Chilled lemonade with fresh mint.",
                        Ingredients = "Lemon, mint, sugar",
                        Price = 40
                    },
                    new()
                    {
                        Name = "Iced Latte",
                        Description = "Espresso with cold milk over ice.",
                        Ingredients = "Espresso, milk, ice",
                        Price = 60
                    }
                }
            }
        };

        await context.Categories.AddRangeAsync(categories);

        await context.SaveChangesAsync();
    }

    // ============================================================
    // تعبئة الطاولات
    // ============================================================

    private static async Task SeedTablesAsync(AppDbContext context)
    {
        if (await context.Tables.AnyAsync())
            return;

        var capacities = new[] { 2, 2, 4, 4, 4, 6, 6, 8 };

        var tables = capacities.Select((capacity, index) =>
            new Table
            {
                Number = index + 1,
                Capacity = capacity,
                IsActive = true
            });

        await context.Tables.AddRangeAsync(tables);

        await context.SaveChangesAsync();
    }

    // ============================================================
    // تعبئة كود الخصم الأساسي
    // ============================================================

    private static async Task SeedPromoCodesAsync(AppDbContext context)
    {
        if (await context.PromoCodes.AnyAsync())
            return;

        await context.PromoCodes.AddAsync(new PromoCode
        {
            Code = "WELCOME10",
            DiscountPercent = 10,
            ExpiryDate = DateTime.UtcNow.AddMonths(6),
            MaxUsage = 100,
            IsActive = true
        });

        await context.SaveChangesAsync();
    }

    // ============================================================
    // بيانات تجريبية موسعة
    // ============================================================

    private static readonly (
        string Category,
        string Name,
        string Description,
        string Ingredients,
        decimal Price,
        bool Available
    )[] ExtraDishes =
    {
        ("Starters", "Garlic Shrimp",
            "Shrimp sauteed in garlic butter with chili and parsley.",
            "Shrimp, garlic, butter, chili, parsley", 165m, true),

        ("Starters", "Caesar Salad",
            "Crisp romaine, parmesan and croutons with classic dressing.",
            "Romaine, parmesan, croutons, anchovy dressing", 95m, true),

        ("Starters", "Hummus and Warm Pita",
            "Smooth chickpea hummus with olive oil and warm pita.",
            "Chickpeas, tahini, lemon, olive oil, pita", 65m, true),

        ("Main Courses", "Seafood Linguine",
            "Linguine with shrimp, calamari and mussels in a light tomato sauce.",
            "Linguine, shrimp, calamari, mussels, tomato", 240m, true),

        ("Main Courses", "Beef Burger",
            "Grilled beef patty with cheddar, caramelized onion and fries.",
            "Beef, cheddar, onion, brioche bun, potato", 175m, true),

        ("Main Courses", "Lamb Chops",
            "Four herb-crusted lamb chops with roasted vegetables.",
            "Lamb, rosemary, garlic, seasonal vegetables", 420m, true),

        ("Main Courses", "Mushroom Risotto",
            "Creamy arborio rice with wild mushrooms and parmesan.",
            "Arborio rice, mushrooms, parmesan, white wine", 185m, true),

        ("Main Courses", "Truffle Pasta",
            "Tagliatelle in truffle cream sauce. Back soon.",
            "Tagliatelle, truffle, cream, parmesan", 260m, false),

        ("Desserts", "Panna Cotta",
            "Silky vanilla panna cotta with berry compote.",
            "Cream, vanilla, gelatin, berries", 80m, true),

        ("Desserts", "Baklava Selection",
            "Honey and pistachio baklava, served warm.",
            "Phyllo, pistachio, honey, butter", 75m, true),

        ("Drinks", "Sparkling Water",
            "Chilled sparkling water with lemon.",
            "Sparkling water, lemon", 30m, true),

        ("Drinks", "Fresh Mango Juice",
            "Thick fresh mango juice.",
            "Mango", 55m, true),

        ("Drinks", "Turkish Coffee",
            "Traditionally brewed, served with a glass of water.",
            "Coffee, cardamom", 35m, true)
    };

    // ============================================================
    // العملاء التجريبيون
    // ============================================================

    private static readonly (
        string Email,
        string Name,
        string Phone,
        string Address
    )[] DemoCustomers =
    {
        ("sara.ahmed@example.com", "Sara Ahmed",
            "01012345678", "12 Al Gomhoria Street, Apartment 4"),

        ("omar.hassan@example.com", "Omar Hassan",
            "01123456789", "7 Port Said Street, Floor 2"),

        ("mona.khaled@example.com", "Mona Khaled",
            "01234567890", "25 University Street, Building B"),

        ("youssef.ali@example.com", "Youssef Ali",
            "01512345678", "3 Al Nasr Street, Apartment 11"),

        ("nour.ibrahim@example.com", "Nour Ibrahim",
            "01098765432", "18 Garden Street, Villa 6")
    };

    // ============================================================
    // توزيع التقييمات
    // ============================================================

    private static readonly int[] Ratings =
    {
        5, 5, 5, 5, 4, 4, 4, 3, 3, 2
    };

    // ============================================================
    // أدوات مساعدة
    // ============================================================

    private static string ShortName(string fullName)
    {
        var parts = fullName.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries);

        return parts.Length == 0
            ? "Guest"
            : parts.Length == 1
                ? parts[0]
                : $"{parts[0]} {parts[^1][0]}.";
    }

    private static string CommentFor(int rating, Random rnd)
    {
        var good = new[]
        {
            "Fresh and generous portion.",
            "Arrived hot, will order again.",
            "Best thing on the menu.",
            "Great flavor, worth the price.",
            "Cooked perfectly."
        };

        var mid = new[]
        {
            "Good, but a little salty.",
            "Tasty, though smaller than expected."
        };

        var low = new[]
        {
            "Arrived lukewarm.",
            "Not what I expected."
        };

        var pool = rating >= 4
            ? good
            : rating == 3
                ? mid
                : low;

        return pool[rnd.Next(pool.Length)];
    }

    // ============================================================
    // إنشاء مستخدم تجريبي
    // ============================================================

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string password,
        string role,
        string? phone = null,
        string? address = null,
        DateTime? createdUtc = null)
    {
        var existing = await userManager.FindByEmailAsync(email);

        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, role))
            {
                var roleResult =
                    await userManager.AddToRoleAsync(existing, role);

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to assign role {role} to {email}: " +
                        string.Join(", ",
                            roleResult.Errors.Select(e => e.Description)));
                }
            }

            return existing;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            PhoneNumber = phone,
            Address = address,
            CreatedAt = createdUtc ?? DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to seed user {email}: " +
                string.Join(", ",
                    result.Errors.Select(e => e.Description)));
        }

        var addRoleResult =
            await userManager.AddToRoleAsync(user, role);

        if (!addRoleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to assign role {role} to {email}: " +
                string.Join(", ",
                    addRoleResult.Errors.Select(e => e.Description)));
        }

        return user;
    }

    // ============================================================
    // أصناف إضافية
    // ============================================================

    private static async Task SeedMoreMenuAsync(AppDbContext context)
    {
        var categories =
            await context.Categories.ToDictionaryAsync(c => c.Name);

        var existing = (
            await context.MenuItems
                .Select(m => m.Name)
                .ToListAsync()
        ).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var added = false;

        foreach (var d in ExtraDishes)
        {
            if (existing.Contains(d.Name) ||
                !categories.TryGetValue(d.Category, out var category))
                continue;

            context.MenuItems.Add(new MenuItem
            {
                Name = d.Name,
                Description = d.Description,
                Ingredients = d.Ingredients,
                Price = d.Price,
                IsAvailable = d.Available,
                CategoryId = category.Id
            });

            added = true;

            existing.Add(d.Name);
        }

        if (added)
            await context.SaveChangesAsync();
    }

    // ============================================================
    // أكواد خصم إضافية
    // ============================================================

    private static async Task SeedExtraPromoCodesAsync(
        AppDbContext context)
    {
        var extra = new[]
        {
            new PromoCode
            {
                Code = "SUMMER20",
                DiscountPercent = 20,
                ExpiryDate = DateTime.UtcNow.AddDays(60),
                MaxUsage = 50,
                IsActive = true
            },

            new PromoCode
            {
                Code = "EXPIRED10",
                DiscountPercent = 10,
                ExpiryDate = DateTime.UtcNow.AddDays(-10),
                MaxUsage = 100,
                IsActive = true
            },

            new PromoCode
            {
                Code = "VIP50",
                DiscountPercent = 50,
                ExpiryDate = DateTime.UtcNow.AddMonths(3),
                MaxUsage = 1,
                UsedCount = 1,
                IsActive = true
            },

            new PromoCode
            {
                Code = "PAUSED15",
                DiscountPercent = 15,
                ExpiryDate = DateTime.UtcNow.AddMonths(2),
                MaxUsage = 100,
                IsActive = false
            }
        };

        var existing = (
            await context.PromoCodes
                .Select(p => p.Code)
                .ToListAsync()
        ).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toAdd = extra
            .Where(p => !existing.Contains(p.Code))
            .ToList();

        if (toAdd.Count == 0)
            return;

        await context.PromoCodes.AddRangeAsync(toAdd);

        await context.SaveChangesAsync();
    }

    // ============================================================
    // عملاء وطلبات وتقييمات ومفضلة وحجوزات
    // ============================================================

    private static async Task SeedSampleActivityAsync(
        AppDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        if (await userManager.FindByEmailAsync(StaffEmail) is not null)
            return;

        var dishes = await context.MenuItems
            .Where(m => m.IsAvailable)
            .OrderBy(m => m.Id)
            .ToListAsync();

        if (dishes.Count == 0)
            return;

        var promo = await context.PromoCodes
            .FirstOrDefaultAsync(p => p.Code == "WELCOME10");

        var rnd = new Random(2026);

        var now = DateTime.UtcNow;

        var customers = new List<ApplicationUser>();

        foreach (var c in DemoCustomers)
        {
            customers.Add(await EnsureUserAsync(
                userManager,
                c.Email,
                c.Name,
                "Customer@123",
                ApplicationRole.Names.Customer,
                c.Phone,
                c.Address,
                now.AddDays(-rnd.Next(7, 45))));
        }

        var mainCustomer =
            await userManager.FindByEmailAsync(CustomerEmail);

        if (mainCustomer is not null)
            customers.Add(mainCustomer);

        if (customers.Count == 0)
            return;

        ApplicationUser Pick() =>
            customers[rnd.Next(customers.Count)];

        var orders = new List<Order>();

        var orderNo = 0;

        Order BuildOrder(
            ApplicationUser user,
            DateTime createdUtc,
            OrderStatus status,
            PaymentMethod method,
            PaymentStatus payment,
            bool usePromo)
        {
            orderNo++;

            var lines = dishes
                .OrderBy(_ => rnd.Next())
                .Take(rnd.Next(1, 5))
                .Select(d => new OrderItem
                {
                    MenuItemId = d.Id,
                    ItemName = d.Name,
                    UnitPrice = d.Price,
                    Quantity = rnd.Next(1, 4),
                    CreatedAt = createdUtc
                })
                .ToList();

            var subTotal =
                lines.Sum(l => l.UnitPrice * l.Quantity);

            var applyPromo = usePromo && promo is not null;

            var discount = applyPromo
                ? Math.Round(
                    subTotal * promo!.DiscountPercent / 100m, 2)
                : 0m;

            if (applyPromo)
                promo!.UsedCount++;

            return new Order
            {
                OrderNumber =
                    $"ORD-{createdUtc:yyyyMMdd}-D{orderNo:D5}",

                UserId = user.Id,
                Status = status,
                PaymentMethod = method,
                PaymentStatus = payment,

                DeliveryAddress =
                    user.Address ?? DemoCustomers[0].Address,

                PhoneNumber =
                    user.PhoneNumber ?? DemoCustomers[0].Phone,

                Notes = rnd.NextDouble() < 0.2
                    ? "Please ring the bell."
                    : null,

                SubTotal = subTotal,
                DiscountAmount = discount,
                Total = subTotal - discount,

                PromoCodeId = applyPromo
                    ? promo!.Id
                    : null,

                StripeSessionId =
                    method == PaymentMethod.Stripe &&
                    payment == PaymentStatus.Paid
                        ? $"cs_test_demo_{orderNo:D4}"
                        : null,

                CreatedAt = createdUtc,
                Items = lines
            };
        }

        var todayStart = RestaurantClock.TodayStartUtc;

        var minutesToday = Math.Max(
            2,
            (int)(now - todayStart).TotalMinutes);

        var todayPlan =
            new (OrderStatus Status,
                 PaymentMethod Method,
                 PaymentStatus Payment)[]
        {
            (OrderStatus.Delivered, PaymentMethod.CashOnDelivery, PaymentStatus.Paid),
            (OrderStatus.OutForDelivery, PaymentMethod.CashOnDelivery, PaymentStatus.Pending),
            (OrderStatus.Preparing, PaymentMethod.CashOnDelivery, PaymentStatus.Pending),
            (OrderStatus.Pending, PaymentMethod.CashOnDelivery, PaymentStatus.Pending),
            (OrderStatus.Pending, PaymentMethod.CashOnDelivery, PaymentStatus.Pending),
            (OrderStatus.Pending, PaymentMethod.Stripe, PaymentStatus.Pending)
        };

        foreach (var p in todayPlan)
        {
            orders.Add(BuildOrder(
                Pick(),
                todayStart.AddMinutes(rnd.Next(1, minutesToday)),
                p.Status,
                p.Method,
                p.Payment,
                usePromo: false));
        }

        for (var daysAgo = 1; daysAgo <= 9; daysAgo++)
        {
            var count = rnd.Next(2, 5);

            for (var i = 0; i < count; i++)
            {
                var created = todayStart
                    .AddDays(-daysAgo)
                    .AddHours(rnd.Next(11, 23))
                    .AddMinutes(rnd.Next(0, 60));

                if (rnd.NextDouble() < 0.12)
                {
                    orders.Add(BuildOrder(
                        Pick(),
                        created,
                        OrderStatus.Cancelled,
                        PaymentMethod.CashOnDelivery,
                        PaymentStatus.Pending,
                        false));
                }
                else
                {
                    var card = rnd.NextDouble() < 0.4;

                    orders.Add(BuildOrder(
                        Pick(),
                        created,
                        OrderStatus.Delivered,
                        card
                            ? PaymentMethod.Stripe
                            : PaymentMethod.CashOnDelivery,
                        PaymentStatus.Paid,
                        rnd.NextDouble() < 0.15));
                }
            }
        }

        var reviewed = new HashSet<(string UserId, int MenuItemId)>();

        var reviews = new List<Review>();

        foreach (var order in orders.Where(
                     o => o.Status == OrderStatus.Delivered))
        {
            foreach (var line in order.Items)
            {
                if (rnd.NextDouble() > 0.45 ||
                    !reviewed.Add((order.UserId, line.MenuItemId)))
                    continue;

                var rating = Ratings[rnd.Next(Ratings.Length)];

                var author = customers.First(
                    c => c.Id == order.UserId);

                var when = order.CreatedAt.AddHours(
                    rnd.Next(2, 30));

                if (when > now)
                    when = now;

                reviews.Add(new Review
                {
                    UserId = author.Id,
                    UserName = ShortName(author.FullName),
                    MenuItemId = line.MenuItemId,
                    Rating = rating,
                    Comment = rnd.NextDouble() < 0.35
                        ? null
                        : CommentFor(rating, rnd),
                    CreatedAt = when
                });
            }
        }

        var favorites = new List<Favorite>();

        foreach (var customer in customers)
        {
            foreach (var dish in dishes
                         .OrderBy(_ => rnd.Next())
                         .Take(rnd.Next(2, 5)))
            {
                favorites.Add(new Favorite
                {
                    UserId = customer.Id,
                    MenuItemId = dish.Id
                });
            }
        }

        var reservations = new List<Reservation>();

        var tables = await context.Tables
            .Where(t => t.IsActive)
            .OrderBy(t => t.Capacity)
            .ThenBy(t => t.Number)
            .ToListAsync();

        if (tables.Count > 0)
        {
            var nowLocal = RestaurantClock.Now;

            var bookingPlan =
                new (
                    int Days,
                    double Hour,
                    int Guests,
                    ReservationStatus Status,
                    string? Request
                )[]
            {
                (1, 20, 2, ReservationStatus.Pending,
                    "Anniversary dinner, a quiet table if possible."),
                (2, 19.5, 4, ReservationStatus.Pending, null),
                (3, 21, 6, ReservationStatus.Pending,
                    "Birthday, we'll bring a cake."),
                (1, 13.5, 3, ReservationStatus.Confirmed, null),
                (4, 20, 2, ReservationStatus.Confirmed, null),
                (-3, 20, 4, ReservationStatus.Confirmed, null),
                (-5, 19, 2, ReservationStatus.Cancelled, null),
                (-6, 21, 5, ReservationStatus.Rejected,
                    "Large group, flexible on time.")
            };

            for (var i = 0; i < bookingPlan.Length; i++)
            {
                var b = bookingPlan[i];

                var when = nowLocal.Date
                    .AddDays(b.Days)
                    .Add(TimeSpan.FromHours(b.Hour));

                var table = tables.FirstOrDefault(t =>
                    t.Capacity >= b.Guests &&
                    !reservations.Any(r =>
                        r.TableId == t.Id &&
                        Math.Abs(
                            (r.ReservationDate - when).TotalHours
                        ) < 2));

                if (table is null)
                    continue;

                var guest = customers[i % customers.Count];

                reservations.Add(new Reservation
                {
                    UserId = guest.Id,
                    CustomerName = guest.FullName,
                    PhoneNumber =
                        guest.PhoneNumber ?? DemoCustomers[0].Phone,
                    TableId = table.Id,
                    ReservationDate = when,
                    GuestsCount = b.Guests,
                    SpecialRequest = b.Request,
                    Status = b.Status
                });
            }
        }

        context.Orders.AddRange(orders);
        context.Reviews.AddRange(reviews);
        context.Favorites.AddRange(favorites);
        context.Reservations.AddRange(reservations);

        await context.SaveChangesAsync();

        await EnsureUserAsync(
            userManager,
            StaffEmail,
            "Demo Staff",
            StaffPassword,
            ApplicationRole.Names.Staff);
    }

    // ============================================================
    // داتا كبيرة اختيارية
    // ============================================================

    private const string BulkMarkerEmail = "bulk.marker@example.com";

    private static readonly string[] FirstNames =
    {
        "Ahmed", "Mohamed", "Mahmoud", "Omar", "Youssef",
        "Karim", "Hassan", "Tarek", "Khaled", "Ali",
        "Sara", "Mona", "Nour", "Salma", "Hana",
        "Laila", "Dina", "Mariam", "Yasmin", "Rana"
    };

    private static readonly string[] LastNames =
    {
        "Hassan", "Ibrahim", "Mostafa", "Fathy", "Salem",
        "Nabil", "Adel", "Samir", "Farouk", "Zaki",
        "Mansour", "Gamal", "Fawzy", "Ragab", "Shawky"
    };

    private static readonly string[] Streets =
    {
        "Al Gomhoria Street", "Port Said Street",
        "University Street", "Al Nasr Street",
        "Garden Street", "El Mashaya Street",
        "Sea Street", "Al Horreya Street"
    };

    private static readonly string[] OrderNotes =
    {
        "Please ring the bell.",
        "No onions, please.",
        "Call when you arrive.",
        "Leave it with the doorman.",
        "Extra napkins, please."
    };

    private static readonly string[] BookingNotes =
    {
        "Window table if possible.",
        "Birthday dinner.",
        "Business meeting.",
        "High chair needed.",
        "Quiet table, please."
    };

    private static async Task SeedBulkActivityAsync(
        AppDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        if (await userManager.FindByEmailAsync(BulkMarkerEmail) is not null)
            return;

        var dishes = await context.MenuItems
            .Where(m => m.IsAvailable)
            .OrderBy(m => m.Id)
            .ToListAsync();

        if (dishes.Count == 0)
            return;

        var tables = await context.Tables
            .Where(t => t.IsActive)
            .OrderBy(t => t.Capacity)
            .ThenBy(t => t.Number)
            .ToListAsync();

        var promos = await context.PromoCodes
            .Where(p => p.IsActive &&
                        (p.Code == "WELCOME10" || p.Code == "SUMMER20"))
            .ToListAsync();

        var rnd = new Random(7070);

        var now = DateTime.UtcNow;

        var todayStart = RestaurantClock.TodayStartUtc;

        var minutesToday = Math.Max(
            2,
            (int)(now - todayStart).TotalMinutes);

        // --------------------------------------------------------
        // العملاء
        // --------------------------------------------------------

        var customers = new List<ApplicationUser>();

        for (var i = 0; i < 30; i++)
        {
            var first = FirstNames[i % FirstNames.Length];

            var last = LastNames[(i * 7 + 3) % LastNames.Length];

            var email =
                $"{first}.{last}{i + 1}@example.com".ToLowerInvariant();

            var phone =
                "01" +
                new[] { '0', '1', '2', '5' }[rnd.Next(4)] +
                rnd.Next(10000000, 100000000);

            var address =
                $"{rnd.Next(1, 60)} {Streets[rnd.Next(Streets.Length)]}, Apartment {rnd.Next(1, 30)}";

            customers.Add(await EnsureUserAsync(
                userManager,
                email,
                $"{first} {last}",
                "Customer@123",
                ApplicationRole.Names.Customer,
                phone,
                address,
                now.AddDays(-rnd.Next(10, 90))));
        }

        ApplicationUser PickCustomer() =>
            customers[
                (int)(Math.Pow(rnd.NextDouble(), 1.8) * customers.Count)
            ];

        // --------------------------------------------------------
        // الطلبات
        // --------------------------------------------------------

        var orders = new List<Order>();

        var seq = 0;

        Order Build(
            ApplicationUser user,
            DateTime createdUtc,
            OrderStatus status,
            PaymentMethod method,
            PaymentStatus payment)
        {
            seq++;

            var lines = dishes
                .OrderBy(_ => rnd.Next())
                .Take(rnd.Next(1, 6))
                .Select(d => new OrderItem
                {
                    MenuItemId = d.Id,
                    ItemName = d.Name,
                    UnitPrice = d.Price,
                    Quantity = rnd.Next(1, 4),
                    CreatedAt = createdUtc
                })
                .ToList();

            var subTotal =
                lines.Sum(l => l.UnitPrice * l.Quantity);

            PromoCode? promo = null;

            if (status != OrderStatus.Cancelled &&
                rnd.NextDouble() < 0.18)
            {
                promo = promos
                    .Where(p => p.UsedCount < p.MaxUsage)
                    .OrderBy(_ => rnd.Next())
                    .FirstOrDefault();
            }

            var discount = promo is null
                ? 0m
                : Math.Round(
                    subTotal * promo.DiscountPercent / 100m, 2);

            if (promo is not null)
                promo.UsedCount++;

            return new Order
            {
                OrderNumber =
                    $"ORD-{createdUtc:yyyyMMdd}-Z{seq:D5}",

                UserId = user.Id,

                Status = status,

                PaymentMethod = method,

                PaymentStatus = payment,

                DeliveryAddress =
                    user.Address ?? "12 Al Gomhoria Street",

                PhoneNumber =
                    user.PhoneNumber ?? "01012345678",

                Notes = rnd.NextDouble() < 0.15
                    ? OrderNotes[rnd.Next(OrderNotes.Length)]
                    : null,

                SubTotal = subTotal,

                DiscountAmount = discount,

                Total = subTotal - discount,

                PromoCodeId = promo?.Id,

                StripeSessionId =
                    method == PaymentMethod.Stripe &&
                    (payment is PaymentStatus.Paid or PaymentStatus.Refunded)
                        ? $"cs_test_bulk_{seq:D5}"
                        : null,

                CreatedAt = createdUtc,

                Items = lines
            };
        }

        // آخر 60 يوم

        for (var daysAgo = 1; daysAgo <= 60; daysAgo++)
        {
            var dayStart = todayStart.AddDays(-daysAgo);

            var weekday =
                RestaurantClock.UtcToLocal(dayStart.AddHours(12)).DayOfWeek;

            var busy =
                weekday is DayOfWeek.Friday or DayOfWeek.Saturday;

            var count = busy
                ? rnd.Next(7, 12)
                : rnd.Next(3, 8);

            for (var i = 0; i < count; i++)
            {
                var hour = rnd.NextDouble() < 0.4
                    ? rnd.Next(13, 16)
                    : rnd.Next(19, 23);

                var created = dayStart
                    .AddHours(hour)
                    .AddMinutes(rnd.Next(0, 60));

                var user = PickCustomer();

                var card = rnd.NextDouble() < 0.45;

                if (rnd.NextDouble() < 0.07)
                {
                    if (card)
                    {
                        orders.Add(Build(
                            user,
                            created,
                            OrderStatus.Cancelled,
                            PaymentMethod.Stripe,
                            rnd.NextDouble() < 0.5
                                ? PaymentStatus.Refunded
                                : PaymentStatus.Failed));
                    }
                    else
                    {
                        orders.Add(Build(
                            user,
                            created,
                            OrderStatus.Cancelled,
                            PaymentMethod.CashOnDelivery,
                            PaymentStatus.Pending));
                    }
                }
                else
                {
                    orders.Add(Build(
                        user,
                        created,
                        OrderStatus.Delivered,
                        card
                            ? PaymentMethod.Stripe
                            : PaymentMethod.CashOnDelivery,
                        PaymentStatus.Paid));
                }
            }
        }

        // --------------------------------------------------------
        // طلبات النهارده بكل الحالات
        // --------------------------------------------------------

        var todayPlan =
            new (OrderStatus Status,
                 PaymentMethod Method,
                 PaymentStatus Payment)[]
        {
            (OrderStatus.Pending, PaymentMethod.CashOnDelivery, PaymentStatus.Pending),
            (OrderStatus.Pending, PaymentMethod.CashOnDelivery, PaymentStatus.Pending),
            (OrderStatus.Pending, PaymentMethod.Stripe, PaymentStatus.Paid),
            (OrderStatus.Preparing, PaymentMethod.CashOnDelivery, PaymentStatus.Pending),
            (OrderStatus.Preparing, PaymentMethod.Stripe, PaymentStatus.Paid),
            (OrderStatus.OutForDelivery, PaymentMethod.CashOnDelivery, PaymentStatus.Pending),
            (OrderStatus.OutForDelivery, PaymentMethod.CashOnDelivery, PaymentStatus.Pending),
            (OrderStatus.Delivered, PaymentMethod.CashOnDelivery, PaymentStatus.Paid)
        };

        foreach (var plan in todayPlan)
        {
            orders.Add(Build(
                PickCustomer(),
                todayStart.AddMinutes(rnd.Next(1, minutesToday)),
                plan.Status,
                plan.Method,
                plan.Payment));
        }

        // --------------------------------------------------------
        // التقييمات
        // --------------------------------------------------------

        var reviewed =
            new HashSet<(string UserId, int MenuItemId)>();

        var reviews = new List<Review>();

        foreach (var order in orders.Where(
                     o => o.Status == OrderStatus.Delivered))
        {
            foreach (var line in order.Items)
            {
                if (rnd.NextDouble() > 0.30 ||
                    !reviewed.Add((order.UserId, line.MenuItemId)))
                    continue;

                var rating = Ratings[rnd.Next(Ratings.Length)];

                var author = customers.First(
                    c => c.Id == order.UserId);

                var when = order.CreatedAt.AddHours(
                    rnd.Next(2, 48));

                if (when > now)
                    when = now;

                reviews.Add(new Review
                {
                    UserId = author.Id,

                    UserName = ShortName(author.FullName),

                    MenuItemId = line.MenuItemId,

                    Rating = rating,

                    Comment = rnd.NextDouble() < 0.35
                        ? null
                        : CommentFor(rating, rnd),

                    CreatedAt = when
                });
            }
        }

        // --------------------------------------------------------
        // المفضلة
        // --------------------------------------------------------

        var favorites = new List<Favorite>();

        foreach (var customer in customers)
        {
            foreach (var dish in dishes
                         .OrderBy(_ => rnd.Next())
                         .Take(rnd.Next(2, 7)))
            {
                favorites.Add(new Favorite
                {
                    UserId = customer.Id,
                    MenuItemId = dish.Id
                });
            }
        }

        // --------------------------------------------------------
        // الحجوزات
        // --------------------------------------------------------

        var reservations = new List<Reservation>();

        if (tables.Count > 0)
        {
            var nowLocal = RestaurantClock.Now;

            var booked = (await context.Reservations
                    .Where(r =>
                        r.Status == ReservationStatus.Pending ||
                        r.Status == ReservationStatus.Confirmed)
                    .Select(r => new
                    {
                        r.TableId,
                        r.ReservationDate
                    })
                    .ToListAsync())
                .Select(r => (r.TableId, Date: r.ReservationDate))
                .ToList();

            void AddBooking(
                int dayOffset,
                ReservationStatus status)
            {
                var when = nowLocal.Date
                    .AddDays(dayOffset)
                    .AddMinutes(12 * 60 + rnd.Next(0, 21) * 30);

                var guests =
                    new[] { 2, 2, 2, 3, 4, 4, 4, 5, 6, 8 }[rnd.Next(10)];

                var occupies =
                    status is ReservationStatus.Pending or ReservationStatus.Confirmed;

                var table = tables.FirstOrDefault(t =>
                    t.Capacity >= guests &&
                    (!occupies ||
                     !booked.Any(b =>
                         b.TableId == t.Id &&
                         Math.Abs((b.Date - when).TotalHours) < 2)));

                if (table is null)
                    return;

                var guest = customers[rnd.Next(customers.Count)];

                reservations.Add(new Reservation
                {
                    UserId = guest.Id,

                    CustomerName = guest.FullName,

                    PhoneNumber =
                        guest.PhoneNumber ?? "01012345678",

                    TableId = table.Id,

                    ReservationDate = when,

                    GuestsCount = guests,

                    SpecialRequest =
                        rnd.NextDouble() < 0.25
                            ? BookingNotes[rnd.Next(BookingNotes.Length)]
                            : null,

                    Status = status
                });

                if (occupies)
                    booked.Add((table.Id, when));
            }

            // آخر 30 يوم

            for (var d = 1; d <= 30; d++)
            {
                var n = rnd.Next(1, 3);

                for (var k = 0; k < n; k++)
                {
                    var roll = rnd.NextDouble();

                    AddBooking(
                        -d,
                        roll < 0.70
                            ? ReservationStatus.Confirmed
                            : roll < 0.90
                                ? ReservationStatus.Cancelled
                                : ReservationStatus.Rejected);
                }
            }

            // أول 21 يوم جاية

            for (var d = 1; d <= 21; d++)
            {
                if (rnd.NextDouble() < 0.9)
                {
                    AddBooking(
                        d,
                        rnd.NextDouble() < 0.4
                            ? ReservationStatus.Pending
                            : ReservationStatus.Confirmed);
                }
            }
        }

        // --------------------------------------------------------
        // حفظ البيانات
        // --------------------------------------------------------

        context.Orders.AddRange(orders);

        context.Reviews.AddRange(reviews);

        context.Favorites.AddRange(favorites);

        context.Reservations.AddRange(reservations);

        await context.SaveChangesAsync();

        // إنشاء العلامة في النهاية
        await EnsureUserAsync(
            userManager,
            BulkMarkerEmail,
            "Bulk Seed Marker",
            "Customer@123",
            ApplicationRole.Names.Customer);
    }
}
