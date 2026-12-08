using Microsoft.Extensions.Primitives; // عشان IChangeToken وCancellationChangeToken

namespace Restaurant.Application.Services.Caching; // مساحة اسم خدمات الكاش

// بيمسح كل عناصر كاش المنيو مرة واحدة. كل عنصر في الكاش بيتربط بـ "توكن"، ولما نلغي التوكن كلهم يتمسحوا
public sealed class MenuCacheInvalidator
{
    private CancellationTokenSource _source = new(); // مصدر التوكن الحالي

    // توكن بيتربط بكل عنصر بنحطه في الكاش
    public IChangeToken GetToken() => new CancellationChangeToken(Volatile.Read(ref _source).Token);

    // مسح الكاش كله: نلغي التوكن القديم (فكل اللي مربوط بيه يتمسح) ونبدأ بتوكن جديد
    public void Invalidate()
    {
        var old = Interlocked.Exchange(ref _source, new CancellationTokenSource()); // نبدّل ذرياً، فمفيش تعارض لو طلبين مع بعض
        old.Cancel(); // الإلغاء هو اللي بيمسح عناصر الكاش
    }
}