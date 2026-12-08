namespace Restaurant.Infrastructure.Payments; // مساحة اسم الدفع

// كلاس بيتملى من قسم "Stripe" في الإعدادات (Options Pattern)
public class StripeSettings
{
    public const string SectionName = "Stripe"; // اسم القسم، بنستخدمه بدل ما نكتب النص في أكتر من مكان

    public string SecretKey { get; set; } = string.Empty;     // المفتاح السري (sk_test_...)، مينفعش يتحط في الـ Git
    public string WebhookSecret { get; set; } = string.Empty; // سر التوقيع (whsec_...)، بنتحقق بيه إن الإشعار جاي من Stripe فعلاً
    public string Currency { get; set; } = "egp";             // العملة، الجنيه المصري
}