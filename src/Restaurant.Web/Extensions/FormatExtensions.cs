using System.Globalization;            // عشان CultureInfo
using Restaurant.Application.Common;   // عشان RestaurantClock
using Restaurant.Application.DTOs;     // عشان OrderDto
using Restaurant.Domain.Enums;         // عشان OrderStatus وPaymentMethod وPaymentStatus

namespace Restaurant.Web.Extensions; // مساحة اسم الـ Extensions

public static class FormatExtensions // ميثودات تنسيق بنستخدمها في الـ Views والـ Controllers
{
    // 120 يبقى "EGP 120"، و150.5 يبقى "EGP 150.5". InvariantCulture عشان الشكل ميتغيرش حسب لغة جهاز الزائر
    public static string Egp(this decimal amount)
        => $"EGP {amount.ToString("0.##", CultureInfo.InvariantCulture)}";

    // وقت UTC (زي CreatedAt) بتوقيت المطعم وبشكل مقروء
    public static string ToRestaurantTime(this DateTime utc)
        => RestaurantClock.UtcToLocal(utc).ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    // اسم قصير للحالة (بيظهر في القوائم وخطوات التتبع)
    public static string ToLabel(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Received",
        OrderStatus.Preparing => "Preparing",
        OrderStatus.OutForDelivery => "On its way",
        OrderStatus.Delivered => "Delivered",
        OrderStatus.Cancelled => "Cancelled",
        _ => status.ToString()
    };

    // جملة كاملة بتوصف الحالة للعميل (بتظهر في صفحة الطلب وفي الإشعارات)
    public static string ToMessage(this OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Your order has been received.",
        OrderStatus.Preparing => "The kitchen is preparing your order.",
        OrderStatus.OutForDelivery => "Your order is on its way.",
        OrderStatus.Delivered => "Your order has been delivered. Enjoy!",
        OrderStatus.Cancelled => "Your order was cancelled.",
        _ => status.ToString()
    };

    // ملخص طريقة الدفع وحالته في جملة واحدة
    public static string PaymentSummary(this OrderDto order) => (order.PaymentMethod, order.PaymentStatus) switch
    {
        (PaymentMethod.CashOnDelivery, PaymentStatus.Paid) => "Cash on delivery, paid",
        (PaymentMethod.CashOnDelivery, _) => "Cash on delivery, pay when it arrives",
        (PaymentMethod.Stripe, PaymentStatus.Paid) => "Paid by card",
        (PaymentMethod.Stripe, PaymentStatus.Failed) => "Card payment failed",
        (PaymentMethod.Stripe, PaymentStatus.Refunded) => "Refunded to your card",
        _ => "Waiting for card payment"
    };

    // اسم حالة الحجز زي ما العميل والأدمن بيشوفوها
    public static string ToLabel(this ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "Waiting for confirmation",
        ReservationStatus.Confirmed => "Confirmed",
        ReservationStatus.Rejected => "Declined",
        ReservationStatus.Cancelled => "Cancelled",
        _ => status.ToString()
    };

    // موعد الحجز متخزن بتوقيت المطعم أصلاً (مش UTC)، فبنعرضه زي ما هو من غير تحويل
    public static string ToLocalDisplay(this DateTime local)
        => local.ToString("ddd d MMM yyyy, HH:mm", CultureInfo.InvariantCulture);
}