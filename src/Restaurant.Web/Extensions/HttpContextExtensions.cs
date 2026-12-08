using System.Security.Claims; // عشان ClaimTypes

namespace Restaurant.Web.Extensions; // مساحة اسم الـ Extensions

// ميثودات مساعدة على HttpContext، أهمها تحديد "صاحب السلة" سواء مسجل أو ضيف
public static class HttpContextExtensions
{
    private const string GuestCookieName = "restaurant_guest"; // اسم كوكي الضيف
    private const string GuestPrefix = "guest-";               // بادئة معرف الضيف
    private const string GuestItemKey = "__guest_id";          // مفتاح تخزين مؤقت جوه الطلب الحالي

    // رقم المستخدم المسجل، أو null لو ضيف
    public static string? GetUserId(this HttpContext context)
        => context.User.FindFirstValue(ClaimTypes.NameIdentifier);

    // معرف الضيف صالح لو بادئته صح وطوله صح (guest- + 32 حرف)، وبكده مستحيل يتطابق مع رقم مستخدم حقيقي
    private static bool IsValidGuestId(string? value)
        => value is not null && value.StartsWith(GuestPrefix) && value.Length == GuestPrefix.Length + 32;

    // معرف الضيف الحالي من غير ما ننشئ واحد جديد (بنستخدمها وقت دمج السلة بعد الـ Login)
    public static string? GetGuestId(this HttpContext context)
    {
        if (context.Items[GuestItemKey] is string cached) return cached; // اتعمل في نفس الطلب

        return context.Request.Cookies.TryGetValue(GuestCookieName, out var value) && IsValidGuestId(value)
            ? value
            : null;
    }

    // صاحب السلة: المستخدم لو مسجل، وإلا معرف الضيف (وبننشئه لو أول زيارة)
    public static string GetCartOwnerId(this HttpContext context)
    {
        var userId = context.GetUserId();
        if (userId is not null) return userId; // مسجل دخول

        var existing = context.GetGuestId();
        if (existing is not null) return existing; // ضيف راجع

        var guestId = GuestPrefix + Guid.NewGuid().ToString("N"); // معرف جديد عشوائي (128 bit) يستحيل تخمينه
        context.Items[GuestItemKey] = guestId; // بنخزنه في الطلب الحالي، لأن الكوكي اللي هنكتبه مش هيتقرا إلا في الطلب الجاي

        context.Response.Cookies.Append(GuestCookieName, guestId, new CookieOptions
        {
            HttpOnly = true,                         // JavaScript مايقدرش يقراه
            IsEssential = true,                      // ضروري لعمل السلة
            SameSite = SameSiteMode.Lax,             // حماية من CSRF مع السماح بالتنقل العادي
            Secure = context.Request.IsHttps,        // على HTTPS فقط لما نكون على HTTPS
            Expires = DateTimeOffset.UtcNow.AddDays(30) // صالح 30 يوم
        });

        return guestId;
    }

    // نمسح كوكي الضيف بعد ما سلته اندمجت في سلة المستخدم
    public static void ClearGuestId(this HttpContext context)
    {
        context.Items.Remove(GuestItemKey);
        context.Response.Cookies.Delete(GuestCookieName);
    }
    // هل الطلب جاي من JavaScript (fetch/AJAX)؟ بنحتاجها عشان نرد JSON بدل صفحة HTML
    public static bool IsAjax(this HttpRequest request)
        => request.Headers["X-Requested-With"] == "XMLHttpRequest"
           || request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
}