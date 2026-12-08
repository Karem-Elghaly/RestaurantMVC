using Restaurant.Application.Common; // عشان Result

namespace Restaurant.Web.Services; // مساحة اسم خدمات الـ Web

// بتحفظ صور الأصناف على القرص بشكل آمن
public class ImageStorage
{
    public const long MaxBytes = 2 * 1024 * 1024;                                   // أقصى حجم 2 ميجا
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" }; // SVG ممنوع عمداً لأنه ممكن يشيل سكريبت
    private const string UrlPrefix = "/uploads/menu/";                              // المسار العام للصور

    private readonly string _folder; // مكان الحفظ الفعلي على القرص

    public ImageStorage(IWebHostEnvironment env)
        => _folder = Path.Combine(env.WebRootPath, "uploads", "menu"); // wwwroot/uploads/menu

    // بنقرا أول بايتات الملف ونتأكد إنها بصمة صورة حقيقية، لأن الامتداد ونوع المحتوى اللي بيبعتهم المتصفح ممكن يتزوّروا
    private static bool LooksLikeImage(string extension, byte[] h) => extension switch
    {
        ".jpg" or ".jpeg" => h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,                                  // JPEG
        ".png" => h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A, // PNG
        ".webp" => h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46                              // "RIFF"
                   && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50,                       // "WEBP"
        _ => false
    };

    public async Task<Result<string>> SaveAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length == 0) return Result<string>.Failure("The image file is empty.");
        if (file.Length > MaxBytes) return Result<string>.Failure("The image must be 2 MB or smaller.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant(); // الامتداد بحروف صغيرة
        if (!AllowedExtensions.Contains(extension))
            return Result<string>.Failure("Use a JPG, PNG or WebP image.");

        await using var input = file.OpenReadStream(); // مجرى بيانات الملف المرفوع

        var header = new byte[12];                                                  // أول 12 بايت تكفي لكل البصمات
        var read = await input.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (read < header.Length || !LooksLikeImage(extension, header))
            return Result<string>.Failure("That file isn't a valid image.");

        input.Seek(0, SeekOrigin.Begin); // نرجع لأول الملف عشان ننسخه كامل

        Directory.CreateDirectory(_folder); // نتأكد الفولدر موجود

        // اسم عشوائي من عندنا، ومبنستخدمش اسم الملف الأصلي أبداً (بيمنع تخريب المسارات وتضارب الأسماء)
        var fileName = $"{Guid.NewGuid():N}{extension}";

        await using var output = File.Create(Path.Combine(_folder, fileName));
        await input.CopyToAsync(output, cancellationToken); // ننسخ المحتوى

        return Result<string>.Success(UrlPrefix + fileName); // نرجع المسار العام اللي هيتخزن في الداتابيز
    }

    // حذف صورة قديمة. بنقبل بس المسارات اللي بتبدأ بمسارنا
    public void Delete(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith(UrlPrefix)) return;

        var path = Path.Combine(_folder, Path.GetFileName(url)); // GetFileName بتشيل أي ../ فمفيش حد يقدر يخرج برا الفولدر

        try { if (File.Exists(path)) File.Delete(path); }
        catch (IOException) { /* الملف مشغول أو اتمسح، مش مشكلة تكسر العملية */ }
    }
}