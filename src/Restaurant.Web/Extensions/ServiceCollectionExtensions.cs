using System.Globalization;                                    // عشان CultureInfo
using System.Security.Claims;                                  // عشان ClaimTypes
using System.Threading.RateLimiting;                           // عشان RateLimitPartition وMetadataName
using FluentValidation;                                        // عشان AddValidatorsFromAssemblyContaining
using Microsoft.AspNetCore.Identity;                           // عشان SecurityStampValidatorOptions
using Microsoft.AspNetCore.RateLimiting;                       // عشان AddRateLimiter
using Microsoft.EntityFrameworkCore;                           // عشان UseSqlServer
using Microsoft.Extensions.Caching.Memory;                     // عشان IMemoryCache
using Restaurant.Application.Interfaces.Repositories;          // عشان IUnitOfWork
using Restaurant.Application.Interfaces.Services;              // عشان الـ Services والـ IPaymentService
using Restaurant.Application.Services;                         // عشان تنفيذات الـ Services
using Restaurant.Application.Services.Caching;                 // عشان الـ Decorators والـ Invalidator
using Restaurant.Application.Validators;                       // عشان CreateMenuItemValidator
using Restaurant.Infrastructure.Data;                          // عشان AppDbContext
using Restaurant.Infrastructure.Identity;                      // عشان ApplicationUser وApplicationRole
using Restaurant.Infrastructure.Payments;                      // عشان StripeSettings وStripePaymentService
using Restaurant.Infrastructure.Repositories;                  // عشان UnitOfWork

namespace Restaurant.Web.Extensions; // مساحة اسم الـ Extensions

public static class ServiceCollectionExtensions // ميثودات بتضيف خدمات على IServiceCollection
{
    // ================= البنية التحتية: داتابيز وهوية ودفع =================
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // الـ DbContext مع SQL Server، والـ Connection String من الإعدادات
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        // نظام الـ Identity بالمستخدم والدور بتوعنا
        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Password.RequiredLength = 8;              // الباسورد 8 حروف على الأقل
            options.Password.RequireDigit = true;             // لازم رقم
            options.Password.RequireLowercase = true;         // لازم حرف صغير
            options.Password.RequireUppercase = true;         // لازم حرف كبير
            options.Password.RequireNonAlphanumeric = false;  // الرموز مش إجبارية

            options.User.RequireUniqueEmail = true;           // الإيميل ميتكررش

            options.Lockout.MaxFailedAccessAttempts = 5;      // بعد 5 محاولات غلط الحساب يتقفل
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10); // لمدة 10 دقايق
        })
            .AddEntityFrameworkStores<AppDbContext>() // المستخدمين والأدوار في الداتابيز
            .AddDefaultTokenProviders();              // توكنات (إعادة تعيين الباسورد مثلاً)

        // إعدادات كوكي تسجيل الدخول
        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";               // غير مسجل يتحول هنا
            options.AccessDeniedPath = "/Account/AccessDenied"; // مسجل بس معندوش صلاحية يتحول هنا
            options.ExpireTimeSpan = TimeSpan.FromDays(7);      // صالحة 7 أيام
            options.SlidingExpiration = true;                   // بتتجدد مع الاستخدام
            options.Cookie.HttpOnly = true;                     // JavaScript مايقراهاش (حماية XSS)

            // لطلبات الـ AJAX بنرد 401 بدل Redirect لصفحة الدخول
            options.Events.OnRedirectToLogin = context =>
            {
                if (context.Request.IsAjax())
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                }

                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };

            // نفس الفكرة لو مسجل بس معندوش صلاحية
            options.Events.OnRedirectToAccessDenied = context =>
            {
                if (context.Request.IsAjax())
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                }

                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };
        });

        // الكوكي بتتحقق من الـ Security Stamp كل دقيقة بدل 30
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.FromMinutes(1));

        services.AddScoped<IUnitOfWork, UnitOfWork>(); // نسخة لكل Request، بتشارك نفس الـ DbContext

        // قسم "Stripe" من الإعدادات (User Secrets في التطوير)
        services.Configure<StripeSettings>(configuration.GetSection(StripeSettings.SectionName));
        services.AddScoped<IPaymentService, StripePaymentService>();

        return services;
    }

    // ================= طبقة الـ Application: الخدمات والـ Validators والكاش =================
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateMenuItemValidator>();

        services.AddMemoryCache();
        services.AddSingleton<MenuCacheInvalidator>();

        // الـ Decorator: بنسجل الخدمة الحقيقية، وبعدين العقد بيرجّع النسخة اللي ملفوفة بالكاش
        services.AddScoped<CategoryService>();
        services.AddScoped<ICategoryService>(sp => new CachedCategoryService(
            sp.GetRequiredService<CategoryService>(),
            sp.GetRequiredService<IMemoryCache>(),
            sp.GetRequiredService<MenuCacheInvalidator>()));

        services.AddScoped<MenuService>();
        services.AddScoped<IMenuService>(sp => new CachedMenuService(
            sp.GetRequiredService<MenuService>(),
            sp.GetRequiredService<IMemoryCache>(),
            sp.GetRequiredService<MenuCacheInvalidator>()));

        services.AddScoped<IPromoCodeService, PromoCodeService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IFavoriteService, FavoriteService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }

    // ================= تحديد معدل الطلبات (Rate Limiting) =================

    // رقم الـ IP للعميل.
    // ملحوظة: ورا Proxy (زي Azure) لازم نفعّل Forwarded Headers
    // عشان ده يبقى IP العميل الحقيقي مش الـ Proxy.
    private static string ClientIp(HttpContext context) =>
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    public static IServiceCollection AddAppRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // سياسة "auth": الدخول والتسجيل.
            // 15 محاولة كل 5 دقايق لكل IP.
            options.AddPolicy("auth", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: ClientIp(context),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 15,
                        Window = TimeSpan.FromMinutes(5),
                        QueueLimit = 0
                    }));

            // سياسة "promo": فحص كود الخصم.
            // 10 محاولات في الدقيقة لكل مستخدم.
            options.AddPolicy("promo", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                                  ?? ClientIp(context),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            // إنشاء الطلبات وبدء الدفع:
            // 10 طلبات كل 10 دقايق لكل مستخدم.
            options.AddPolicy("orders", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? ClientIp(context),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(10),
                        QueueLimit = 0
                    }));

            // طلبات الحجز:
            // 6 طلبات كل 10 دقايق لكل مستخدم.
            options.AddPolicy("booking", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? ClientIp(context),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 6,
                        Window = TimeSpan.FromMinutes(10),
                        QueueLimit = 0
                    }));

            // الإضافة للسلة:
            // 60 طلب في الدقيقة لكل IP.
            options.AddPolicy("cart", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    ClientIp(context),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 60,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            // لما طلب يترفض: نقول للعميل يستنى قد إيه،
            // وللـ AJAX نرد JSON.
            options.OnRejected = async (context, cancellationToken) =>
            {
                var http = context.HttpContext;

                if (context.Lease.TryGetMetadata(
                    MetadataName.RetryAfter,
                    out var retryAfter))
                {
                    http.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds))
                        .ToString(CultureInfo.InvariantCulture);
                }

                if (http.Request.IsAjax())
                {
                    await http.Response.WriteAsJsonAsync(
                        new
                        {
                            success = false,
                            message = "Too many attempts. Please wait a moment and try again."
                        },
                        cancellationToken);
                }
            };
        });

        return services;
    }
}