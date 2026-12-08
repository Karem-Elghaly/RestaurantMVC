using Microsoft.Extensions.Logging;                      // عشان ILogger
using Microsoft.Extensions.Options;                      // عشان IOptions
using Restaurant.Application.Common;                     // عشان Result
using Restaurant.Application.DTOs;                       // عشان OrderDto
using Restaurant.Application.Interfaces.Services;        // عشان IPaymentService وأنواع النتائج
using Stripe;                                            // عشان StripeClient وEventUtility وStripeException
using Stripe.Checkout;                                   // عشان Session وSessionService
// Aliases: Stripe عندها كلاسات بنفس أسماء الـ Enums بتاعتنا، فبنحدد بالظبط إحنا قصدنا أنهي واحد
using DomainOrderStatus = Restaurant.Domain.Enums.OrderStatus;
using DomainPaymentMethod = Restaurant.Domain.Enums.PaymentMethod;
using DomainPaymentStatus = Restaurant.Domain.Enums.PaymentStatus;

namespace Restaurant.Infrastructure.Payments; // مساحة اسم الدفع

public class StripePaymentService : IPaymentService // بينفذ العقد اللي في Application
{
    private const string NotConfiguredMessage = "Online payment is not configured at the moment."; // رسالة لو المفاتيح مش موجودة

    private readonly StripeSettings _settings;               // الإعدادات
    private readonly ILogger<StripePaymentService> _logger;  // للتسجيل
    private readonly StripeClient? _client;                  // عميل Stripe، وبيكون null لو المفتاح مش موجود

    public StripePaymentService(IOptions<StripeSettings> options, ILogger<StripePaymentService> logger)
    {
        _settings = options.Value; // نقرا الإعدادات
        _logger = logger;          // نخزن الـ Logger

        // بنعمل عميل خاص بالمفتاح ده (بدل StripeConfiguration.ApiKey الـ static) ومعمولش لو المفتاح فاضي، فالتطبيق مبيقعش
        _client = string.IsNullOrWhiteSpace(_settings.SecretKey) ? null : new StripeClient(_settings.SecretKey);
    }

    // تحويل الجنيه لأصغر وحدة (قرش): Stripe بيتعامل بالأعداد الصحيحة، يعني 150.50 جنيه = 15050
    private static long ToMinorUnits(decimal amount)
        => (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

    public async Task<Result<CheckoutSessionResult>> CreateCheckoutSessionAsync(
        OrderDto order, string successUrl, string cancelUrl)
    {
        var client = _client;                                                       // نسخة محلية عشان فحص null يتتبع صح
        if (client is null) return Result<CheckoutSessionResult>.Failure(NotConfiguredMessage);

        // فحوصات على الطلب قبل ما نكلم Stripe
        if (order.PaymentMethod != DomainPaymentMethod.Stripe)
            return Result<CheckoutSessionResult>.Failure("This order is not set to be paid online.");
        if (order.PaymentStatus == DomainPaymentStatus.Paid)
            return Result<CheckoutSessionResult>.Failure("This order has already been paid.");
        if (order.Status == DomainOrderStatus.Cancelled)
            return Result<CheckoutSessionResult>.Failure("Cancelled orders cannot be paid.");
        if (order.Total <= 0)
            return Result<CheckoutSessionResult>.Failure("Orders with a zero total cannot be paid online.");

        // Stripe بيستبدل {CHECKOUT_SESSION_ID} برقم الجلسة وهو بيرجّع العميل، فلو الـ Controller نسيها نضيفها إحنا
        if (!successUrl.Contains("{CHECKOUT_SESSION_ID}"))
            successUrl += (successUrl.Contains('?') ? "&" : "?") + "session_id={CHECKOUT_SESSION_ID}";

        var currency = _settings.Currency.ToLowerInvariant(); // Stripe بيطلب العملة بحروف صغيرة

        try
        {
            var options = new SessionCreateOptions
            {
                Mode = "payment",                          // دفع لمرة واحدة (مش اشتراك)
                SuccessUrl = successUrl,                   // يروح هنا بعد النجاح
                CancelUrl = cancelUrl,                     // يروح هنا لو رجع من غير ما يدفع
                ClientReferenceId = order.Id.ToString(),   // بنربط الجلسة برقم الطلب، وبنرجع نقراه من الجلسة بعدين
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),// الجلسة بتنتهي بعد 30 دقيقة (أقل مدة تسمح بيها Stripe)
                Metadata = new Dictionary<string, string>  // بيانات إضافية بتظهر في لوحة Stripe
                {
                    ["order_id"] = order.Id.ToString(),
                    ["order_number"] = order.OrderNumber
                },
                // سطر في صفحة الدفع لكل صنف في الطلب
                LineItems = order.Items.Select(i => new SessionLineItemOptions
                {
                    Quantity = i.Quantity,                 // الكمية
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = currency,               // العملة
                        UnitAmount = ToMinorUnits(i.UnitPrice), // سعر الوحدة بالقروش
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = i.ItemName              // اسم الصنف اللي بيظهر للعميل
                        }
                    }
                }).ToList()
            };

            // لو في خصم بكود ترويجي: بنعمل Coupon لمرة واحدة بقيمة الخصم، فالإجمالي في صفحة Stripe يطابق إجمالي طلبنا بالظبط
            var discountMinor = ToMinorUnits(order.DiscountAmount);
            if (discountMinor > 0)
            {
                var coupon = await new CouponService(client).CreateAsync(new CouponCreateOptions
                {
                    AmountOff = discountMinor,    // قيمة الخصم بالقروش
                    Currency = currency,          // نفس العملة
                    Duration = "once",            // بيتطبق مرة واحدة
                    MaxRedemptions = 1,           // بيتستخدم مرة واحدة بس
                    Name = "Promo discount"       // الاسم اللي بيظهر في الصفحة
                });

                options.Discounts = new List<SessionDiscountOptions> { new() { Coupon = coupon.Id } }; // نربطه بالجلسة
            }

            var session = await new SessionService(client).CreateAsync(options); // نكلم Stripe وننشئ الجلسة

            return Result<CheckoutSessionResult>.Success(new CheckoutSessionResult(session.Id, session.Url));
        }
        catch (StripeException ex) // أي خطأ من Stripe (مفتاح غلط، شبكة، بيانات مرفوضة...)
        {
            _logger.LogError(ex, "Stripe checkout session creation failed for order {OrderId}", order.Id); // نسجل التفاصيل للمطور
            return Result<CheckoutSessionResult>.Failure("We couldn't start the online payment. Please try again."); // ونرجع رسالة عامة للعميل من غير تفاصيل داخلية
        }
    }

    public async Task<Result<int>> VerifyPaymentAsync(string sessionId)
    {
        var client = _client;
        if (client is null) return Result<int>.Failure(NotConfiguredMessage);

        // أرقام جلسات Stripe بتبدأ بـ cs_، فده فحص سريع بيمنع إننا نكلم Stripe بقيم عشوائية
        if (string.IsNullOrWhiteSpace(sessionId) || !sessionId.StartsWith("cs_"))
            return Result<int>.Failure("Invalid payment session.");

        try
        {
            var session = await new SessionService(client).GetAsync(sessionId); // بنسأل Stripe مباشرة، ومبنصدقش أي حاجة جاية من المتصفح

            if (session.PaymentStatus != "paid") // لازم تكون مدفوعة فعلاً
                return Result<int>.Failure("Payment has not been completed.");

            if (!int.TryParse(session.ClientReferenceId, out var orderId)) // رقم الطلب اللي ربطناه وقت الإنشاء
                return Result<int>.Failure("This payment session is not linked to an order.");

            return Result<int>.Success(orderId);
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe payment verification failed for session {SessionId}", sessionId);
            return Result<int>.Failure("We couldn't verify your payment. If you were charged, please contact us.");
        }
    }

    public Task<Result<PaymentWebhookResult>> HandleWebhookAsync(string payload, string signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(_settings.WebhookSecret))
            return Task.FromResult(Result<PaymentWebhookResult>.Failure(NotConfiguredMessage));

        Event stripeEvent; // الحدث بعد التحقق

        try
        {
            // بيتحقق من التوقيع، يعني إن الإشعار جاي من Stripe فعلاً ومحدش عدّل فيه، وإنه مش قديم (تأخير أقصى 5 دقايق)
            // throwOnApiVersionMismatch: false عشان لو نسخة Stripe API في حسابك مختلفة عن نسخة المكتبة ميرفضش الحدث
            stripeEvent = EventUtility.ConstructEvent(
                payload, signatureHeader, _settings.WebhookSecret, throwOnApiVersionMismatch: false);
        }
        catch (StripeException ex) // توقيع غلط أو بيانات تالفة
        {
            _logger.LogWarning(ex, "Rejected a Stripe webhook with an invalid signature");
            return Task.FromResult(Result<PaymentWebhookResult>.Failure("Invalid webhook signature."));
        }

        // احنا مهتمين بأحداث الـ Checkout Session بس
        if (stripeEvent.Data.Object is not Session session)
            return Task.FromResult(Result<PaymentWebhookResult>.Success(
                new PaymentWebhookResult(PaymentWebhookOutcome.Ignored)));

        // نقرا رقم الطلب اللي ربطناه
        int? orderId = int.TryParse(session.ClientReferenceId, out var id) ? id : null;

        var outcome = stripeEvent.Type switch
        {
            // الدفع نجح. completed ممكن تيجي والدفع لسه معلّق (طرق دفع غير الكارت)، فبنشترط paid
            "checkout.session.completed" or "checkout.session.async_payment_succeeded"
                when session.PaymentStatus == "paid" => PaymentWebhookOutcome.Paid,

            // الدفع فشل أو الجلسة انتهت من غير دفع
            "checkout.session.async_payment_failed" or "checkout.session.expired" => PaymentWebhookOutcome.Failed,

            _ => PaymentWebhookOutcome.Ignored // أي حدث تاني
        };

        if (orderId is null) outcome = PaymentWebhookOutcome.Ignored; // لو الجلسة مش مرتبطة بطلب عندنا نتجاهلها

        return Task.FromResult(Result<PaymentWebhookResult>.Success(
            new PaymentWebhookResult(outcome, orderId, session.Id)));
    }

    public async Task<Result> RefundAsync(string sessionId)
    {
        var client = _client;
        if (client is null) return Result.Failure(NotConfiguredMessage);

        if (string.IsNullOrWhiteSpace(sessionId) || !sessionId.StartsWith("cs_"))
            return Result.Failure("Invalid payment session.");

        try
        {
            var session = await new SessionService(client).GetAsync(sessionId); // نجيب الجلسة

            if (string.IsNullOrEmpty(session.PaymentIntentId)) // مفيش عملية دفع مرتبطة، يعني مفيش حاجة نرجّعها
                return Result.Failure("No completed payment was found for this order.");

            await new RefundService(client).CreateAsync(
                new RefundCreateOptions { PaymentIntent = session.PaymentIntentId },        // نسترجع المبلغ كامل
                new RequestOptions { IdempotencyKey = $"refund-{sessionId}" });             // نفس المفتاح = نفس العملية، فمفيش استرجاع مرتين لو الطلب اتكرر

            return Result.Success();
        }
        catch (StripeException ex) when (ex.StripeError?.Code == "charge_already_refunded")
        {
            return Result.Success(); // اتسترجع قبل كده، فالنتيجة المطلوبة متحققة
        }
        catch (StripeException ex)
        {
            _logger.LogError(ex, "Stripe refund failed for session {SessionId}", sessionId);
            return Result.Failure("The refund could not be processed. Please try again or refund from the Stripe dashboard.");
        }
    }
}