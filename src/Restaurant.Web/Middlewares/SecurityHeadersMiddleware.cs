namespace Restaurant.Web.Middlewares; // مساحة اسم الـ Middlewares

// بيضيف هيدرات أمان على كل رد، وبيقول للمتصفح "إيه المسموح وإيه الممنوع" في الصفحة
public class SecurityHeadersMiddleware
{
    // سياسة الـ CSP: المتصفح هيرفض أي سكريبت أو ملف مش جاي من المصادر المذكورة هنا
    private const string ContentSecurityPolicy =
        "default-src 'self'; " +                                   // الافتراضي: من موقعنا بس
        "script-src 'self'; " +                                    // السكريبتات من موقعنا بس، فمفيش سكريبت مزروع يشتغل (حماية XSS)
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " + // الـ CSS من موقعنا وGoogle Fonts. unsafe-inline لأن بنستخدم style="--i:1" في بعض العناصر
        "font-src 'self' https://fonts.gstatic.com; " +            // ملفات الخطوط من Google
        "img-src 'self' data:; " +                                 // الصور من موقعنا، وdata: لأيقونة زرار القائمة على الموبايل
        "connect-src 'self'; " +                                   // الـ fetch والـ SignalR لموقعنا بس
        "form-action 'self' https://checkout.stripe.com; " +       // الفورمات بتبعت لموقعنا، والتحويل لصفحة Stripe مسموح (المتصفح بيطبق القاعدة دي على الـ Redirect كمان)
        "frame-ancestors 'none'; " +                               // محدش يقدر يحط موقعنا جوه iframe (حماية Clickjacking)
        "base-uri 'self'; " +                                      // محدش يغيّر الـ base URL بحقن HTML
        "object-src 'none'";                                       // مفيش Flash أو Plugins

    private readonly RequestDelegate _next;   // الخطوة اللي بعدينا
    private readonly string _cspHeaderName;   // اسم هيدر الـ CSP حسب البيئة

    public SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment env)
    {
        _next = next; // نخزن الخطوة التالية

        // في التطوير بنستخدم Report-Only: المتصفح بيبلّغ عن المخالفات في الـ Console من غير ما يمنع حاجة،
        // لأن أدوات التطوير (Hot Reload) بتحقن سكريبتات، وفي الإنتاج بنفرض السياسة فعلاً
        _cspHeaderName = env.IsDevelopment() ? "Content-Security-Policy-Report-Only" : "Content-Security-Policy";
    }

    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers; // هيدرات الرد

        headers[_cspHeaderName] = ContentSecurityPolicy;                             // سياسة المحتوى
        headers["X-Content-Type-Options"] = "nosniff";                               // المتصفح ميخمّنش نوع الملف، فمفيش ملف نصي يتنفذ كسكريبت
        headers["X-Frame-Options"] = "DENY";                                         // نفس حماية frame-ancestors للمتصفحات القديمة
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";              // منبعتش الرابط الكامل لمواقع تانية
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()"; // نقفل ميزات الجهاز اللي مش محتاجينها
        headers["Cross-Origin-Opener-Policy"] = "same-origin";                       // عزل نافذة موقعنا عن النوافذ التانية

        return _next(context); // نكمل الـ Pipeline
    }
}