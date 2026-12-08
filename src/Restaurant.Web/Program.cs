using System.Net;                               // عشان IPAddress
using System.Globalization;                     // عشان CultureInfo
using Microsoft.AspNetCore.Localization;        // عشان RequestCulture
using Microsoft.AspNetCore.Mvc;                 // عشان AutoValidateAntiforgeryTokenAttribute
using Restaurant.Infrastructure.Data.Seed;      // عشان DbSeeder وSeedOptions
using Restaurant.Web.Extensions;                // عشان AddInfrastructure وغيرها
using Restaurant.Web.Hubs;                      // عشان OrderHub وOrderNotifier
using Restaurant.Web.Middlewares;               // عشان الـ Middlewares
using Restaurant.Web.Services;                  // عشان CheckoutLauncher وImageStorage
using Serilog;                                   // عشان Log وLoggerConfiguration
using Serilog.Events;                            // عشان LogEventLevel

// Logger مؤقت بيشتغل من أول لحظة، عشان لو التطبيق وقع وهو بيبدأ نلاقي السبب مسجل
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

    // الـ Logger الحقيقي: Console + ملفات يومية بتتحفظ 14 يوم
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File("logs/restaurant-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14));

    builder.Services.AddControllersWithViews(options =>
    {
        // حماية CSRF لكل الطلبات اللي بتغيّر بيانات أوتوماتيك
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());

        // الـ DTOs بتتفحص بـ FluentValidation
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    });

    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddApplicationServices();
    builder.Services.AddAppRateLimiting();

    // الكوكي: Secure دايماً خارج التطوير (HTTPS بس)، وSameSite=Lax صراحةً
    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
    });

    // كوكي الـ CSRF كمان
    builder.Services.AddAntiforgery(options =>
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always);

    builder.Services.AddSignalR();
    builder.Services.AddScoped<OrderNotifier>();
    builder.Services.AddScoped<CheckoutLauncher>();
    builder.Services.AddScoped<ImageStorage>();

    var app = builder.Build();

    // شبكة أمان: في بيئة التطوير مفيش غير الجهاز نفسه يقدر يفتح الموقع
    // للتجربة من موبايل على نفس الشبكة:
    // Security:AllowRemoteInDevelopment = true
    if (app.Environment.IsDevelopment() &&
        !app.Configuration.GetValue<bool>("Security:AllowRemoteInDevelopment"))
    {
        app.Use(async (context, next) =>
        {
            var remote = context.Connection.RemoteIpAddress;

            if (remote is not null && !IPAddress.IsLoopback(remote))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            await next();
        });
    }

    // صفحة خطأ شيك لأي رد خطأ من غير محتوى (404 وغيره)
    app.UseStatusCodePagesWithReExecute("/Home/HttpError", "?code={0}");

    app.UseMiddleware<ExceptionHandlingMiddleware>();

    // ثقافة موحدة (en-US) للسيرفر كله
    var culture = new CultureInfo("en-US");

    app.UseRequestLocalization(new RequestLocalizationOptions
    {
        DefaultRequestCulture = new RequestCulture(culture),
        SupportedCultures = new[] { culture },
        SupportedUICultures = new[] { culture }
    });

    app.UseMiddleware<SecurityHeadersMiddleware>();

    // اتصالات SignalR (WebSocket) لازم تيجي من صفحة موقعنا، ومن صفحة موقع تاني مرفوضة
    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments("/hubs") &&
            context.Request.Headers.TryGetValue("Origin", out var origin))
        {
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
                !string.Equals(
                    uri.Authority,
                    context.Request.Host.Value,
                    StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        await next();
    });

    app.UseSerilogRequestLogging();

    if (!app.Environment.IsDevelopment())
        app.UseHsts();

    app.UseHttpsRedirection();

    // الصور المرفوعة: اسم كل صورة GUID عشوائي ومبيتغيرش
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = context =>
        {
            if (context.Context.Request.Path.StartsWithSegments("/uploads"))
                context.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
        }
    });

    app.UseRouting();

    app.UseAuthentication();
    app.UseRateLimiter();
    app.UseAuthorization();

    app.MapStaticAssets();

    app.MapHub<OrderHub>("/hubs/orders");

    app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

    app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}")
        .WithStaticAssets();

    // ===== بيانات البداية من الإعدادات =====
    var seed = app.Configuration.GetSection("Seed");

    var adminEmail = seed["AdminEmail"];
    var adminPassword = seed["AdminPassword"];

    if (app.Environment.IsDevelopment())
    {
        adminEmail ??= "admin@restaurant.com";
        adminPassword ??= "Admin@123";
    }

    // بيانات تجريبية في التطوير تلقائي
    // وفي الإنتاج بس لو فعّلناها بنفسنا
    var includeDemoData = seed.GetValue<bool?>("IncludeDemoData")
                         ?? app.Environment.IsDevelopment();

    // بيانات النشاط الكبيرة (اختيارية)
    var includeBulkData = seed.GetValue<bool>("IncludeBulkData");

    if (string.IsNullOrWhiteSpace(adminEmail) ||
        string.IsNullOrWhiteSpace(adminPassword))
    {
        Log.Warning("No admin account will be created. Set Seed:AdminEmail and Seed:AdminPassword to create one.");
    }

    await DbSeeder.SeedAsync(
        app.Services,
        new SeedOptions(
            adminEmail,
            adminPassword,
            includeDemoData,
            includeBulkData
        )
    );

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}