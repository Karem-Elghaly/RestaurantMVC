namespace Restaurant.Application.Common; // مساحة اسم الأدوات المشتركة

// ساعة المطعم: بنخزن التواريخ التقنية (CreatedAt) بـ UTC، لكن "النهارده" و"ميعاد الحجز" بيتحسبوا بتوقيت القاهرة
public static class RestaurantClock
{
    private static readonly TimeZoneInfo Zone = ResolveZone(); // المنطقة الزمنية، بتتحسب مرة واحدة

    // اسم المنطقة مختلف بين ويندوز (Egypt Standard Time) ولينكس (Africa/Cairo)، فبنجرب الاتنين
    private static TimeZoneInfo ResolveZone()
    {
        foreach (var id in new[] { "Africa/Cairo", "Egypt Standard Time" }) // الأسماء المحتملة
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); } // لو لقيناها نرجعها
            catch (TimeZoneNotFoundException) { }                   // مش موجودة على النظام ده، نجرب اللي بعدها
            catch (InvalidTimeZoneException) { }                    // بيانات المنطقة تالفة، نجرب اللي بعدها
        }

        return TimeZoneInfo.Utc; // لو مفيش أي واحدة نشتغل بـ UTC بدل ما التطبيق يقع
    }

    // الوقت الحالي بتوقيت المطعم
    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

    // بداية "النهارده" بتوقيت UTC، بنطرح الوقت اللي عدى من اليوم المحلي من الوقت الحالي
    // (الطريقة دي بتتجنب Exception منتصف الليل لما التوقيت الصيفي بيبدأ في مصر)
    public static DateTime TodayStartUtc => DateTime.UtcNow - Now.TimeOfDay;

    // تحويل وقت UTC (زي CreatedAt) لتوقيت المطعم
    public static DateTime UtcToLocal(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
}