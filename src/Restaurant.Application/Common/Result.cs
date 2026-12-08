namespace Restaurant.Application.Common; // مساحة اسم الأدوات المشتركة في طبقة الـ Application

// Result بدون بيانات: للعمليات اللي مش بترجع حاجة (زي الحذف أو تغيير الحالة)
public class Result
{
    public bool IsSuccess { get; protected set; } // true لو العملية نجحت

    public string? Error { get; protected set; } // رسالة الخطأ لو فشلت، وnull لو نجحت

    public static Result Success() => new() { IsSuccess = true }; // ميثود جاهزة بترجع نتيجة نجاح

    public static Result Failure(string error) => new() { IsSuccess = false, Error = error }; // ميثود بترجع فشل برسالة
}

// Result<T> بيرجع بيانات من نوع T مع النتيجة، وبيرث من Result عشان ياخد IsSuccess وError
public class Result<T> : Result
{
    public T? Data { get; private set; } // البيانات المرجعة، وبتكون null لو العملية فشلت

    public static Result<T> Success(T data) => new() { IsSuccess = true, Data = data }; // نجاح ومعاه البيانات

    public new static Result<T> Failure(string error) => new() { IsSuccess = false, Error = error }; // فشل برسالة (new عشان نخفي ميثود الأب)
}