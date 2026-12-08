
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Application.Common;
using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces.Services;
using Restaurant.Domain.Enums;
using Restaurant.Web.Extensions;
using Restaurant.Web.Hubs;
using Restaurant.Web.Services;

namespace Restaurant.Web.Controllers;

public class PaymentController : Controller
{
    private readonly IPaymentService _payments;
    private readonly IOrderService _orderService;
    private readonly OrderNotifier _notifier;
    private readonly CheckoutLauncher _launcher;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(
        IPaymentService payments,
        IOrderService orderService,
        OrderNotifier notifier,
        CheckoutLauncher launcher,
        ILogger<PaymentController> logger)
    {
        _payments = payments;
        _orderService = orderService;
        _notifier = notifier;
        _launcher = launcher;
        _logger = logger;
    }

    // بتأكد الدفع على الطلب وتنبّه المطبخ لأول مرة بس
    private async Task<Result> ConfirmPaymentAsync(OrderDto order, string sessionId)
    {
        var wasAlreadyPaid = order.PaymentStatus == PaymentStatus.Paid;

        var result = await _orderService.MarkAsPaidAsync(order.Id, sessionId);

        if (!result.IsSuccess)
        {
            _logger.LogError(
                "Payment received for order {OrderId} but it could not be confirmed: {Error}",
                order.Id,
                result.Error);

            return result;
        }

        if (!wasAlreadyPaid)
            await _notifier.NotifyNewOrderAsync(order);

        return Result.Success();
    }

    // POST: /Payment/Pay/5
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Pay(int id)
    {
        var order = await _orderService.GetByIdAsync(id);

        if (order.UserId != HttpContext.GetUserId())
            return NotFound();

        var launch = await _launcher.BeginAsync(order, Url, Request);

        if (!launch.IsSuccess)
        {
            TempData["Error"] = launch.Error;
            return RedirectToAction("Details", "Orders", new { id });
        }

        return Redirect(launch.Data!);
    }

    // GET: /Payment/Success?session_id=cs_...
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Success(
        [FromQuery(Name = "session_id")] string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
            return RedirectToAction("Index", "Orders");

        // بنتأكد من Stripe إن الجلسة اتدفعت فعلاً
        var verified = await _payments.VerifyPaymentAsync(sessionId);

        if (!verified.IsSuccess)
        {
            TempData["Error"] = verified.Error;
            return RedirectToAction("Index", "Orders");
        }

        var order = await _orderService.GetByIdAsync(verified.Data);

        if (order.UserId != HttpContext.GetUserId())
            return NotFound();

        var confirmed = await ConfirmPaymentAsync(order, sessionId);

        if (!confirmed.IsSuccess)
        {
            TempData["Error"] =
                $"We received your payment, but couldn't confirm order {order.OrderNumber}. Please contact us with that number.";

            return RedirectToAction("Details", "Orders", new { id = order.Id });
        }

        TempData["Success"] = "Payment received. Thank you!";

        return RedirectToAction("Details", "Orders", new { id = order.Id });
    }

    // GET: /Payment/Cancel?orderId=5
    [Authorize]
    [HttpGet]
    public IActionResult Cancel(int orderId)
    {
        TempData["Error"] =
            "Payment was cancelled. Your order is saved, and you can pay whenever you're ready.";

        return RedirectToAction("Details", "Orders", new { id = orderId });
    }

    // POST: /Payment/Webhook
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [HttpPost]
    [RequestSizeLimit(262144)] // 256 KB كحد أقصى لحجم الـ Body
    public async Task<IActionResult> Webhook()
    {
        string payload;

        using (var reader = new StreamReader(Request.Body))
            payload = await reader.ReadToEndAsync();

        var signature = Request.Headers["Stripe-Signature"].ToString();

        var handled = await _payments.HandleWebhookAsync(payload, signature);

        if (!handled.IsSuccess)
            return BadRequest();

        var evt = handled.Data!;

        if (evt.OrderId is null ||
            evt.SessionId is null ||
            evt.Outcome == PaymentWebhookOutcome.Ignored)
        {
            return Ok();
        }

        try
        {
            var order = await _orderService.GetByIdAsync(evt.OrderId.Value);

            if (evt.Outcome == PaymentWebhookOutcome.Paid)
                await ConfirmPaymentAsync(order, evt.SessionId);
            else
                await _orderService.MarkPaymentFailedAsync(order.Id);
        }
        catch (NotFoundException)
        {
            _logger.LogWarning(
                "Stripe webhook referenced an unknown order {OrderId}",
                evt.OrderId);
        }

        // أي استثناء تاني بنسيبه يطلع 500 عشان Stripe تعيد المحاولة
        return Ok();
    }
}
