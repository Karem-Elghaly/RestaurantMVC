using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using FluentValidation;

using Restaurant.Application.DTOs;
using Restaurant.Application.Interfaces.Services;
using Restaurant.Domain.Enums;
using Restaurant.Infrastructure.Identity;
using Restaurant.Infrastructure.Payments;
using Restaurant.Web.Extensions;
using Restaurant.Web.Hubs;
using Restaurant.Web.Services;
using Restaurant.Web.ViewModels;

namespace Restaurant.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrdersController : Controller
{
    private readonly ICartService _cartService;
    private readonly IOrderService _orderService;
    private readonly IPromoCodeService _promoService;
    private readonly IValidator<CreateOrderDto> _validator;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly OrderNotifier _notifier;
    private readonly CheckoutLauncher _launcher;
    private readonly StripeSettings _stripe;

    public OrdersController(
        ICartService cartService,
        IOrderService orderService,
        IPromoCodeService promoService,
        IValidator<CreateOrderDto> validator,
        UserManager<ApplicationUser> userManager,
        OrderNotifier notifier,
        CheckoutLauncher launcher,
        IOptions<StripeSettings> stripeOptions)
    {
        _cartService = cartService;
        _orderService = orderService;
        _promoService = promoService;
        _validator = validator;
        _userManager = userManager;
        _notifier = notifier;
        _launcher = launcher;
        _stripe = stripeOptions.Value;
    }

    private string UserId => HttpContext.GetUserId()!;

    private CheckoutViewModel BuildModel(
        CartDto cart,
        CreateOrderDto form) => new()
        {
            Cart = cart,
            Form = form,
            OnlinePaymentEnabled =
                !string.IsNullOrWhiteSpace(_stripe.SecretKey)
        };

    // ============ Index ============

    public async Task<IActionResult> Index()
        => View(await _orderService.GetUserOrdersAsync(UserId));

    // ============ Checkout ============

    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        var cart = await _cartService.GetCartAsync(UserId);

        if (!cart.Items.Any())
        {
            TempData["Error"] =
                "Your cart is empty. Add a few dishes first.";

            return RedirectToAction("Index", "Cart");
        }

        var user = await _userManager.GetUserAsync(User);

        return View(BuildModel(cart, new CreateOrderDto
        {
            DeliveryAddress = user?.Address ?? string.Empty,
            PhoneNumber = user?.PhoneNumber ?? string.Empty,
            PaymentMethod = PaymentMethod.CashOnDelivery
        }));
    }

    [HttpPost]
    [EnableRateLimiting("orders")]
    public async Task<IActionResult> Checkout(
        [Bind(Prefix = "Form")] CreateOrderDto form)
    {
        var cart = await _cartService.GetCartAsync(UserId);

        if (!cart.Items.Any())
        {
            TempData["Error"] = "Your cart is empty.";

            return RedirectToAction("Index", "Cart");
        }

        // التحقق من البيانات
        var validation = await _validator.ValidateAsync(form);

        if (!validation.IsValid)
        {
            validation.AddToModelState(ModelState, "Form");

            return View(BuildModel(cart, form));
        }

        // التأكد من إتاحة الدفع الإلكتروني
        if (form.PaymentMethod == PaymentMethod.Stripe &&
            string.IsNullOrWhiteSpace(_stripe.SecretKey))
        {
            ModelState.AddModelError(
                "Form.PaymentMethod",
                "Online payment isn't available right now. Choose cash on delivery.");

            return View(BuildModel(cart, form));
        }

        // إنشاء الطلب
        var result = await _orderService.CreateOrderAsync(UserId, form);

        if (!result.IsSuccess)
        {
            ModelState.AddModelError(
                string.Empty,
                result.Error!);

            return View(BuildModel(cart, form));
        }

        var order = result.Data!;

        // الدفع عند الاستلام
        if (order.PaymentMethod == PaymentMethod.CashOnDelivery)
        {
            await _notifier.NotifyNewOrderAsync(order);

            TempData["Success"] =
                "Order placed. We'll start preparing it right away.";

            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        // الطلب مجاني بعد الخصم
        if (order.Total <= 0)
        {
            await _orderService.MarkAsPaidAsync(order.Id);

            await _notifier.NotifyNewOrderAsync(order);

            TempData["Success"] =
                "Order placed. Your promo code covered the full amount.";

            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        // بدء الدفع الإلكتروني
        var launch = await _launcher.BeginAsync(order, Url, Request);

        if (!launch.IsSuccess)
        {
            TempData["Error"] =
                launch.Error + " Your order is saved, and you can pay from this page.";

            return RedirectToAction(nameof(Details), new { id = order.Id });
        }

        return Redirect(launch.Data!);
    }

    // ============ Apply Promo ============

    [HttpPost]
    [EnableRateLimiting("promo")]
    public async Task<IActionResult> ApplyPromo(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return BadRequest(new
            {
                success = false,
                message = "Enter a promo code."
            });
        }

        var cart = await _cartService.GetCartAsync(UserId);

        if (!cart.Items.Any())
        {
            return BadRequest(new
            {
                success = false,
                message = "Your cart is empty."
            });
        }

        var result = await _promoService.ValidateAsync(
            code,
            cart.Total,
            UserId);

        if (!result.IsSuccess)
        {
            return BadRequest(new
            {
                success = false,
                message = result.Error
            });
        }

        var discount = result.Data!.DiscountAmount;

        var percent = result.Data.DiscountPercent.ToString(
            "0.##",
            CultureInfo.InvariantCulture);

        return Json(new
        {
            success = true,
            message = $"{percent}% off applied.",
            discount = discount.Egp(),
            total = Math.Max(0, cart.Total - discount).Egp()
        });
    }

    // ============ Details ============

    public async Task<IActionResult> Details(int id)
    {
        var order = await _orderService.GetByIdAsync(id);

        // إخفاء الطلبات التي لا تخص المستخدم
        if (order.UserId != UserId)
            return NotFound();

        return View(order);
    }

    // ============ Cancel ============

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _orderService.CancelOrderAsync(
            id,
            UserId);

        TempData[result.IsSuccess ? "Success" : "Error"] =
            result.IsSuccess
                ? "Your order has been cancelled."
                : result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }
}