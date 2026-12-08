using Microsoft.AspNetCore.Mvc;
using Restaurant.Application.Common;                // عشان Result
using Restaurant.Application.DTOs;                  // عشان OrderDto
using Restaurant.Application.Interfaces.Services;   // عشان IPaymentService

namespace Restaurant.Web.Services; // مساحة اسم خدمات الـ Web

// بيجمع منطق "ابدأ الدفع" في مكان واحد، لأن Checkout وPay (إعادة المحاولة) الاتنين محتاجينه
public class CheckoutLauncher
{
    private readonly IPaymentService _payments; // بوابة الدفع (Stripe حالياً)

    public CheckoutLauncher(IPaymentService payments) => _payments = payments; // الـ DI بيحقنها

    // بيرجع رابط صفحة الدفع اللي هنحوّل العميل عليها
    public async Task<Result<string>> BeginAsync(OrderDto order, IUrlHelper url, HttpRequest request)
    {
        // روابط كاملة (بالدومين) لأن Stripe بترجّع العميل لموقعنا من برا
        var successUrl = url.Action("Success", "Payment", null, request.Scheme);
        var cancelUrl = url.Action("Cancel", "Payment", new { orderId = order.Id }, request.Scheme);

        if (successUrl is null || cancelUrl is null) // مش المفروض يحصل
            return Result<string>.Failure("We couldn't start the online payment. Please try again.");

        // {CHECKOUT_SESSION_ID} بتتبدّل برقم الجلسة وStripe بترجّع العميل، ومحتاجينه عشان نتحقق من الدفع
        var session = await _payments.CreateCheckoutSessionAsync(
            order, successUrl + "?session_id={CHECKOUT_SESSION_ID}", cancelUrl);

        return session.IsSuccess
            ? Result<string>.Success(session.Data!.Url)
            : Result<string>.Failure(session.Error!);
    }
}