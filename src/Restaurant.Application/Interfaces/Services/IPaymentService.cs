using Restaurant.Application.Common; // عشان Result
using Restaurant.Application.DTOs;   // عشان OrderDto

namespace Restaurant.Application.Interfaces.Services; // مساحة اسم عقود الـ Services

// نتيجة إنشاء جلسة الدفع: معرف الجلسة + رابط صفحة الدفع اللي هنحول العميل عليها
public record CheckoutSessionResult(string SessionId, string Url);

// أنواع نتيجة الـ Webhook
public enum PaymentWebhookOutcome
{
    Ignored, // حدث مش مهمنا (بنرد عليه بنجاح عشان البوابة متعيدش إرساله)
    Paid,    // الدفع نجح
    Failed   // الدفع فشل أو الجلسة انتهت
}

// نتيجة معالجة الـ Webhook: إيه اللي حصل، وبتاع أنهي طلب، وأنهي جلسة
public record PaymentWebhookResult(PaymentWebhookOutcome Outcome, int? OrderId = null, string? SessionId = null);

public interface IPaymentService // عقد بوابة الدفع (Stripe حالياً، وممكن نبدلها من غير ما نغيّر باقي الكود)
{
    // أنشئ جلسة دفع للطلب ومعاها رابط النجاح (لازم يحتوي {CHECKOUT_SESSION_ID}) ورابط الإلغاء
    Task<Result<CheckoutSessionResult>> CreateCheckoutSessionAsync(OrderDto order, string successUrl, string cancelUrl);

    // اتأكد إن الجلسة اتدفعت فعلاً من عند البوابة نفسها، وارجع رقم الطلب
    Task<Result<int>> VerifyPaymentAsync(string sessionId);

    // عالج إشعار البوابة التلقائي (بعد التحقق من التوقيع). الفشل هنا معناه توقيع غلط أو إعدادات ناقصة
    Task<Result<PaymentWebhookResult>> HandleWebhookAsync(string payload, string signatureHeader);

    // استرجع فلوس جلسة مدفوعة للعميل
    Task<Result> RefundAsync(string sessionId);
}